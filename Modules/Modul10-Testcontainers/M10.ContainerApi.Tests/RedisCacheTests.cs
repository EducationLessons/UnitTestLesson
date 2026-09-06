using FluentAssertions;
using M10.ContainerApi.Domain;
using M10.ContainerApi.Endpoints;
using M10.ContainerApi.Tests.Infrastructure;

namespace M10.ContainerApi.Tests;

/// <summary>
/// KONU 05 — "Mesaj/altyapı bileşenlerini GERÇEK protokolle test et"
///
/// Redis container'ı; serileştirme, anahtar biçimi, TTL ve bayt semantiği
/// gibi ancak gerçek sunucuda ortaya çıkan riskleri açığa çıkarır.
///
/// Aynı yaklaşım RabbitMQ/Kafka için de geçerlidir:
///   • her teste BENZERSİZ kuyruk/konu adı verin,
///   • GÖZLEMLENEBİLİR bir koşulu SINIRLI süreyle bekleyin (sabit Sleep değil),
///   • yayınlanan ve tüketilen İŞ OLAYLARINI doğrulayın.
/// </summary>
[Collection(InfrastructureCollection.Name)]
public class RedisCacheTests(InfrastructureFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.ResetCacheAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static Ticket NewTicket(string reference) => new()
    {
        Reference = reference,
        Subject = "Kargo gecikmesi",
        CustomerEmail = "musteri@ornek.com",
        Priority = TicketPriority.High,
        CreatedAt = Now,
        Tags = ["lojistik", "acil"],
    };

    [Fact]
    public async Task Cache_RoundTripsCompleteObjectGraph()
    {
        var cache = fixture.CreateCache();
        var ticket = NewTicket("DST-1001");

        await cache.SetAsync(ticket, TimeSpan.FromMinutes(5));
        var cached = await cache.GetAsync("DST-1001");

        // Serileştirme GERÇEKTEN çalışıyor mu? Enum, DateTimeOffset ve
        // List<string> bozulmadan gidip geliyor mu?
        cached.Should().NotBeNull();
        cached!.Reference.Should().Be("DST-1001");
        cached.Priority.Should().Be(TicketPriority.High);
        cached.CreatedAt.Should().Be(Now);
        cached.Tags.Should().BeEquivalentTo(["lojistik", "acil"]);
    }

    [Fact]
    public async Task Cache_ReturnsNullForMissingKey()
    {
        var cache = fixture.CreateCache();

        (await cache.GetAsync("DST-YOK")).Should().BeNull();
    }

    [Fact]
    public async Task Cache_HonoursTimeToLive()
    {
        // TTL davranışı, bellek içi bir sözlükle test EDİLEMEZ.
        // Burada kısa bir TTL kullanıyoruz; bekleme SINIRLI ve gözlemlenebilir.
        var cache = fixture.CreateCache();

        await cache.SetAsync(NewTicket("DST-TTL"), TimeSpan.FromMilliseconds(300));

        (await cache.GetAsync("DST-TTL")).Should().NotBeNull();

        await Task.Delay(TimeSpan.FromMilliseconds(600));

        (await cache.GetAsync("DST-TTL")).Should().BeNull("TTL süresi doldu");
    }

    [Fact]
    public async Task Cache_RemoveDeletesTheKey()
    {
        var cache = fixture.CreateCache();
        await cache.SetAsync(NewTicket("DST-SIL"), TimeSpan.FromMinutes(5));

        (await cache.RemoveAsync("DST-SIL")).Should().BeTrue();
        (await cache.GetAsync("DST-SIL")).Should().BeNull();
    }

    [Fact]
    public async Task GetByReference_PopulatesCacheOnFirstReadAndServesFromCacheAfterwards()
    {
        // CACHE-ASIDE deseninin uçtan uca doğrulaması:
        // İKİ gerçek altyapı (PostgreSQL + Redis) birlikte çalışıyor.
        await using var db = fixture.CreateDbContext();
        var cache = fixture.CreateCache();
        var service = new TicketService(db, cache);

        await service.CreateAsync(NewTicket("DST-2001"));

        // İlk okuma: veritabanından gelir ve önbelleği DOLDURUR.
        (await cache.GetAsync("DST-2001")).Should().BeNull("henüz okunmadı");

        var first = await service.GetByReferenceAsync("DST-2001");
        first.Should().NotBeNull();

        (await cache.GetAsync("DST-2001")).Should().NotBeNull("ilk okuma önbelleği doldurmalı");

        // Veritabanındaki satırı SİLİYORUZ; ama önbellek hâlâ dolu.
        await fixture.ResetDatabaseAsync();

        // İkinci okuma ÖNBELLEKTEN gelir → cache-aside gerçekten çalışıyor.
        var second = await service.GetByReferenceAsync("DST-2001");
        second.Should().NotBeNull();
        second!.Subject.Should().Be("Kargo gecikmesi");
    }

    [Fact]
    public async Task UniqueKeysPerTest_PreventCrossTestInterference()
    {
        // Paylaşılan altyapıda çalışırken BENZERSİZ anahtar kullanmak,
        // testler arası girişimi önlemenin en ucuz yoludur.
        var cache = fixture.CreateCache();
        var reference = $"DST-{Guid.NewGuid():N}"[..20];

        await cache.SetAsync(NewTicket(reference), TimeSpan.FromMinutes(1));

        (await cache.GetAsync(reference)).Should().NotBeNull();
    }
}
