using FluentAssertions;
using M09.IntegrationApi.Data;
using M09.IntegrationApi.Messaging;
using M09.IntegrationApi.Repositories;
using M09.IntegrationApi.Services;
using M09.IntegrationApi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// KONU 02 — BookService'in KARMA integration testi: veritabanı GERÇEK, kuyruk MOCK
/// Test edilen kod: Services/07-BookService.cs + Repositories/04-BookRepository.cs
///
///   • IBookRepository → GERÇEK BookRepository → GERÇEK PostgreSQL
///   • IQueueService   → SAHTE (Moq)
///   • IMemoryCache    → gerçek MemoryCache
///   • ILogger         → NullLogger
///
/// "Integration test" her bağımlılığın gerçek olması demek DEĞİLDİR.
/// Hangi sınırı geçeceğinizi siz seçersiniz; bu testte seçilen sınır VERİTABANI.
///
/// Üç dosyanın karşılaştırması:
///   09-BookServiceUnitTests        → repository MOCK,   kuyruk MOCK    (Docker yok)
///   12-BookServiceMoqIntegration   → repository GERÇEK, kuyruk MOCK    (yalnızca PostgreSQL)
///   10-BookServiceIntegrationTests → repository GERÇEK, kuyruk GERÇEK  (PostgreSQL + RabbitMQ)
///
/// Kuyruğu burada neden mock'luyoruz?
///   • RabbitMQ'nun doğru çalıştığı zaten 11-RabbitMqQueueServiceTests.cs'te kanıtlandı.
///   • Mock, gerçek broker'la kurması zor olan durumu tek satırda kurar:
///     "yayın TAM O ANDA başarısız olursa ne olur?" (son test).
///
/// DOCKER GEREKİR (PostgreSQL). Docker'sız çalıştırmak için: dotnet test --filter "Kapsam!=Docker"
/// </summary>
[Trait("Kapsam", "Docker")]
[Collection(DockerCollection.Name)]
public sealed class BookServiceMoqIntegrationTests(PostgresFixture postgres) : IAsyncLifetime
{
    private AppDbContext _db = null!;

    public async Task InitializeAsync()
    {
        // Her test TEMİZ tablolar + aynı 3 SEED kitapla başlar (Ada, Kayıp Zaman, Zeytin Ağacı).
        await postgres.ResetAsync();
        await postgres.SeedAsync();

        _db = postgres.CreateDbContext();
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task CreateAsync_WithValidRequest_PublishesEventWithTheIdAssignedByTheDatabase()
    {
        var queue = new Mock<IQueueService>();
        var service = new BookService(
            new BookRepository(_db), new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance, queue.Object);

        var result = await service.CreateAsync(
            new CreateBookRequest("978-975-000-001", "Deniz Feneri", "Yeni Yazar", 99.90m, 2025));

        // Unit testte Id'yi (42) mock repository'ye BİZ yazdırmıştık.
        // Burada Id'yi PostgreSQL atıyor; olay o gerçek Id'yi taşımalı.
        await using var verifyDb = postgres.CreateDbContext();
        var savedId = await verifyDb.Books.Where(b => b.Isbn == "978-975-000-001").Select(b => b.Id).SingleAsync();

        result.Book!.Id.Should().Be(savedId);
        queue.Verify(
            q => q.PublishAsync(
                QueueNames.BookCreated,
                new BookCreatedEvent(savedId, "978-975-000-001", "Deniz Feneri", 99.90m),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithSeededIsbn_PublishesNothing()
    {
        var queue = new Mock<IQueueService>();
        var service = new BookService(
            new BookRepository(_db), new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance, queue.Object);

        var result = await service.CreateAsync(
            new CreateBookRequest(SeedIsbns.Ada, "Başka Kitap", "Başka Yazar", 150m, 2025));

        // Çakışmaya GERÇEK sorgu karar verdi (ISBN seed'de var); mock yalnızca gözlemliyor.
        result.Status.Should().Be(CreateBookStatus.DuplicateIsbn);
        queue.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_WhenPublishFails_ThrowsButTheBookStaysInTheDatabase()
    {
        // Gerçek RabbitMQ ile "kayıttan hemen sonra broker çöksün" durumunu kurmak zordur.
        // Mock ile tek satır.
        var queue = new Mock<IQueueService>();
        queue
            .Setup(q => q.PublishAsync(QueueNames.BookCreated, It.IsAny<BookCreatedEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Broker'a ulaşılamıyor."));
        var service = new BookService(
            new BookRepository(_db), new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance, queue.Object);

        var act = () => service.CreateAsync(
            new CreateBookRequest("978-975-000-001", "Deniz Feneri", "Yeni Yazar", 99.90m, 2025));

        await act.Should().ThrowAsync<InvalidOperationException>();

        // BİLİNEN SINIR, testle belgelendi: kullanıcı hata aldı ama kitap KAYDEDİLDİ ve
        // olay hiç yayınlanmadı. Veritabanı ile kuyruk tutarsız. Çözümü Outbox desenidir.
        // Bu sonucu yalnızca GERÇEK veritabanı gösterebilir: mock repository'de "kalan satır" yoktur.
        await using var verifyDb = postgres.CreateDbContext();
        (await verifyDb.Books.AnyAsync(b => b.Isbn == "978-975-000-001")).Should().BeTrue();
    }
}
