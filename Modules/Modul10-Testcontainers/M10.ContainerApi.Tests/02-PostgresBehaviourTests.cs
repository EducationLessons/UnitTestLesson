using FluentAssertions;
using M10.ContainerApi.Domain;
using M10.ContainerApi.Endpoints;
using M10.ContainerApi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace M10.ContainerApi.Tests;

/// <summary>
/// KONU 01 — "Testcontainers tek kullanımlık GERÇEK altyapı sağlar"
///
/// Buradaki her test, SQLite veya EF InMemory ile YAZILAMAZ ya da
/// YANLIŞ sonuç verirdi. Fark tam olarak "sadakat" (fidelity) farkıdır.
/// </summary>
[Collection(InfrastructureCollection.Name)]
public class PostgresBehaviourTests(InfrastructureFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static Ticket NewTicket(
        string reference, string subject = "Kargo gecikmesi", params string[] tags) => new()
    {
        Reference = reference,
        Subject = subject,
        CustomerEmail = "musteri@ornek.com",
        Priority = TicketPriority.Normal,
        CreatedAt = Now,
        Tags = [.. tags],
    };

    [Fact]
    public async Task Migrations_CreateTheExpectedSchema()
    {
        // KONU 04: migration'lar gerçekten uygulandı mı?
        // Bu test, "şema değişikliği bozuldu" hatasını CI'da ERKEN yakalar.
        await using var db = fixture.CreateDbContext();

        var applied = await db.Database.GetAppliedMigrationsAsync();

        applied.Should().NotBeEmpty();
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task UniqueIndex_IsEnforcedByPostgres_WithSpecificErrorCode()
    {
        await using var db = fixture.CreateDbContext();
        db.Tickets.Add(NewTicket("DST-0001"));
        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();
        db.Tickets.Add(NewTicket("DST-0001"));

        var act = async () => await db.SaveChangesAsync();

        // GERÇEK PostgreSQL hata kodu: 23505 = unique_violation.
        // Bu düzeyde bir doğrulama yalnızca üretim sağlayıcısıyla mümkündür.
        var exception = (await act.Should().ThrowAsync<DbUpdateException>()).Which;
        exception.InnerException.Should().BeOfType<PostgresException>()
            .Which.SqlState.Should().Be("23505");
    }

    [Fact]
    public async Task Ilike_IsCaseInsensitive_WhileLikeIsCaseSensitive()
    {
        // KRİTİK SAĞLAYICI FARKI:
        //   SQLite  → LIKE, ASCII için büyük/küçük harf DUYARSIZ.
        //   Postgres→ LIKE DUYARLI; duyarsızlık için ILIKE gerekir.
        // Modül 09'da SQLite ile yazdığımız test bu hatayı ASLA yakalayamazdı.
        await using var db = fixture.CreateDbContext();
        db.Tickets.AddRange(
            NewTicket("DST-0001", "Kargo Gecikmesi"),
            NewTicket("DST-0002", "Fatura Hatası"));
        await db.SaveChangesAsync();

        var service = new TicketService(db, fixture.CreateCache());

        // ILIKE → küçük harfle arasak da bulur.
        (await service.SearchAsync("kargo")).Should().ContainSingle()
            .Which.Reference.Should().Be("DST-0001");

        // LIKE → duyarlı olduğu için küçük harfle BULAMAZ.
        var likeResults = await db.Tickets
            .Where(t => EF.Functions.Like(t.Subject, "%kargo%"))
            .ToListAsync();

        likeResults.Should().BeEmpty("PostgreSQL'de LIKE büyük/küçük harfe duyarlıdır");
    }

    [Fact]
    public async Task ArrayColumn_SupportsContainsQuery()
    {
        // PostgreSQL text[] sütunu ve dizi sorgusu.
        // Ne SQLite ne de EF InMemory bunu üretimdeki gibi çalıştırır.
        await using var db = fixture.CreateDbContext();
        db.Tickets.AddRange(
            NewTicket("DST-0001", "Kargo", "lojistik", "acil"),
            NewTicket("DST-0002", "Fatura", "muhasebe"));
        await db.SaveChangesAsync();

        var service = new TicketService(db, fixture.CreateCache());

        var results = await service.ByTagAsync("acil");

        results.Should().ContainSingle().Which.Reference.Should().Be("DST-0001");
    }

    [Fact]
    public async Task TimestampWithTimeZone_RoundTripsAsUtc()
    {
        // timestamptz davranışı: Postgres değeri UTC olarak saklar.
        await using var db = fixture.CreateDbContext();
        db.Tickets.Add(NewTicket("DST-0001"));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var reloaded = await db.Tickets.SingleAsync();

        reloaded.CreatedAt.Should().Be(Now);
        reloaded.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task Transaction_RollsBackOnFailure()
    {
        await using var db = fixture.CreateDbContext();
        db.Tickets.Add(NewTicket("DST-KALICI"));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            db.Tickets.Add(NewTicket("DST-GERI-ALINACAK"));
            await db.SaveChangesAsync();
            await transaction.RollbackAsync();
        }

        db.ChangeTracker.Clear();

        var references = await db.Tickets.Select(t => t.Reference).ToListAsync();
        references.Should().ContainSingle().Which.Should().Be("DST-KALICI");
    }

    [Fact]
    public async Task Truncate_RestartsIdentitySequence()
    {
        // Alternatif yöntemin (TRUNCATE ... RESTART IDENTITY) GERÇEKTEN kimlik sayacını
        // sıfırladığını doğruluyoruz. Ana sıfırlama yöntemi (ExecuteDeleteAsync) sayacı
        // sıfırlamadığı için önce TRUNCATE ile temiz bir başlangıç alıyoruz.
        await fixture.TruncateDatabaseAsync();

        await using (var db = fixture.CreateDbContext())
        {
            db.Tickets.Add(NewTicket("DST-0001"));
            await db.SaveChangesAsync();
            db.Tickets.Single().Id.Should().Be(1);
        }

        await fixture.TruncateDatabaseAsync();

        await using (var db = fixture.CreateDbContext())
        {
            db.Tickets.Should().BeEmpty();

            db.Tickets.Add(NewTicket("DST-0002"));
            await db.SaveChangesAsync();

            // RESTART IDENTITY sayesinde kimlik yeniden 1'den başlar.
            db.Tickets.Single().Id.Should().Be(1);
        }
    }
}
