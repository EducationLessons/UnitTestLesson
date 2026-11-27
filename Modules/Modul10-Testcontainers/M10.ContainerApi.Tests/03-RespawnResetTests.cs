using FluentAssertions;
using M10.ContainerApi.Domain;
using M10.ContainerApi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace M10.ContainerApi.Tests;

/// <summary>
/// KONU 05 — "Veritabanı durumunu Respawn ile sıfırla"
///
/// Paylaşılan container hızlıdır ama KİRLİDİR: bir testin yazdığı satır
/// bir sonrakine sızar. Üç seçenek var:
///
///   1) Test başına yeni container  → en temiz, en yavaş.
///   2) Elle TRUNCATE              → hızlı ama her yeni tabloda SQL'i güncellersiniz.
///   3) Respawn                    → hızlı, tabloları ve yabancı anahtar sırasını KENDİSİ bulur.
///
/// Bu repo (3)'ü kullanır; (2) karşılaştırma için fixture'da duruyor.
/// Buradaki testler, iki yöntemin ARASINDAKİ FARKI gerçek PostgreSQL'de gösterir.
/// </summary>
[Collection(InfrastructureCollection.Name)]
public class RespawnResetTests(InfrastructureFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static Ticket NewTicket(string reference) => new()
    {
        Reference = reference,
        Subject = "Respawn denemesi",
        CustomerEmail = "musteri@ornek.com",
        Priority = TicketPriority.Normal,
        CreatedAt = Now,
    };

    [Fact]
    public async Task Respawn_DeletesAllRows()
    {
        // Arrange
        await using (var db = fixture.CreateDbContext())
        {
            db.Tickets.AddRange(NewTicket("DST-5001"), NewTicket("DST-5002"));
            await db.SaveChangesAsync();
        }

        // Act
        await fixture.ResetDatabaseAsync();

        // Assert
        await using var check = fixture.CreateDbContext();
        (await check.Tickets.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Respawn_KeepsSchemaAndMigrationHistory()
    {
        // Act
        await fixture.ResetDatabaseAsync();

        // Assert — migration geçmişi TablesToIgnore sayesinde korunur.
        // Silinseydi EF, şemanın hiç kurulmadığını sanıp migration'ları yeniden denerdi.
        await using var db = fixture.CreateDbContext();
        (await db.Database.GetAppliedMigrationsAsync()).Should().NotBeEmpty();
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Respawn_DoesNotRestartIdentity_WhileTruncateRestartIdentityDoes()
    {
        // Arrange — temiz bir başlangıç: kimlik sayacı 1'den başlasın.
        await fixture.TruncateDatabaseAsync();
        int firstId;
        await using (var db = fixture.CreateDbContext())
        {
            var ticket = NewTicket("DST-5101");
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
            firstId = ticket.Id;
        }

        // Act 1 — Respawn ile sıfırla ve yeni satır ekle.
        await fixture.ResetDatabaseAsync();
        int idAfterRespawn;
        await using (var db = fixture.CreateDbContext())
        {
            var ticket = NewTicket("DST-5102");
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
            idAfterRespawn = ticket.Id;
        }

        // Act 2 — TRUNCATE ... RESTART IDENTITY ile sıfırla ve yeni satır ekle.
        await fixture.TruncateDatabaseAsync();
        int idAfterTruncate;
        await using (var db = fixture.CreateDbContext())
        {
            var ticket = NewTicket("DST-5103");
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
            idAfterTruncate = ticket.Id;
        }

        // Assert — DERS: Respawn satırları siler ama sayaç kaldığı yerden devam eder.
        // Bu yüzden testler "Id == 1" gibi sabit kimliklere GÜVENMEMELİ;
        // iş anahtarıyla (Reference) arayın.
        firstId.Should().Be(1);
        idAfterRespawn.Should().Be(firstId + 1);
        idAfterTruncate.Should().Be(1);
    }
}
