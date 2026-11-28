using FluentAssertions;
using M10.ContainerApi.Domain;
using M10.ContainerApi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace M10.ContainerApi.Tests;

/// <summary>
/// KONU 05 — "Veritabanı durumunu testler arasında sıfırla"
///
/// Paylaşılan container hızlıdır ama KİRLİDİR: bir testin yazdığı satır
/// bir sonrakine sızar. Üç seçenek var:
///
///   1) Test başına yeni container      → en temiz, en yavaş.
///   2) EF Core ExecuteDeleteAsync      → hızlı, ek kütüphane yok; kimlik sayacı sıfırlanmaz.
///   3) TRUNCATE ... RESTART IDENTITY   → hızlı, sayacı da sıfırlar; ham SQL.
///
/// Bu repo (2)'yi kullanır; (3) karşılaştırma için fixture'da duruyor.
/// Buradaki testler, iki yöntemin ARASINDAKİ FARKI gerçek PostgreSQL'de gösterir.
/// </summary>
[Collection(InfrastructureCollection.Name)]
public class DatabaseResetTests(InfrastructureFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static Ticket NewTicket(string reference) => new()
    {
        Reference = reference,
        Subject = "Sıfırlama denemesi",
        CustomerEmail = "musteri@ornek.com",
        Priority = TicketPriority.Normal,
        CreatedAt = Now,
    };

    [Fact]
    public async Task ResetDatabaseAsync_WithExistingRows_DeletesAllRows()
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
    public async Task ResetDatabaseAsync_AfterMigrations_KeepsSchemaAndMigrationHistory()
    {
        // Act
        await fixture.ResetDatabaseAsync();

        // Assert — yalnızca Tickets satırları silindi; migration geçmişi tablosuna dokunulmadı.
        // Silinseydi EF, şemanın hiç kurulmadığını sanıp migration'ları yeniden denerdi.
        await using var db = fixture.CreateDbContext();
        (await db.Database.GetAppliedMigrationsAsync()).Should().NotBeEmpty();
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task ResetDatabaseAsync_ComparedToTruncate_DoesNotRestartIdentity()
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

        // Act 1 — ExecuteDeleteAsync (DELETE) ile sıfırla ve yeni satır ekle.
        await fixture.ResetDatabaseAsync();
        int idAfterDelete;
        await using (var db = fixture.CreateDbContext())
        {
            var ticket = NewTicket("DST-5102");
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
            idAfterDelete = ticket.Id;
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

        // Assert — DERS: DELETE satırları siler ama sayaç kaldığı yerden devam eder.
        // Bu yüzden testler "Id == 1" gibi sabit kimliklere GÜVENMEMELİ;
        // iş anahtarıyla (Reference) arayın.
        firstId.Should().Be(1);
        idAfterDelete.Should().Be(firstId + 1);
        idAfterTruncate.Should().Be(1);
    }
}
