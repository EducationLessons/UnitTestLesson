using FluentAssertions;
using M09.IntegrationApi.Domain;
using M09.IntegrationApi.Repositories;
using M09.IntegrationApi.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// KONU 02 — "Unit–integration sınırını tanımla": BookService'in UNIT testi
/// Test edilen kod: M09.IntegrationApi/Services/07-BookService.cs
///
/// BookService üç bağımlılık alır. Unit testte her birine ne veriyoruz?
///
///   • IBookRepository → SAHTE (Moq). Veritabanı yavaş ve dış kaynaktır;
///                       burada sorguları değil, servisin KARARLARINI test ediyoruz.
///   • IMemoryCache    → GERÇEK MemoryCache. Süreç içinde, hızlı, deterministik.
///                       Sahtesini yazmak gerçeğini kullanmaktan daha zor ve daha kırılgan.
///   • ILogger         → NullLogger. Log, bu testlerin doğruladığı bir davranış değil.
///
/// Bu testlerin KANITLADIĞI: doğrulama, çakışma kararı, önbellek kuralları.
/// KANITLAMADIĞI: sorguların doğru SQL'e çevrildiği, benzersiz indeksin çalıştığı.
/// Onlar için → 10-BookServiceIntegrationTests.cs
/// </summary>
public class BookServiceUnitTests
{
    [Fact]
    public async Task CreateAsync_WithInvalidRequest_ReturnsErrorsWithoutCallingRepository()
    {
        var repository = new Mock<IBookRepository>();
        var service = new BookService(
            repository.Object, new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance);

        var result = await service.CreateAsync(
            new CreateBookRequest(Isbn: "", Title: "Başlık", Author: "Yazar", PriceTry: -5m, PublishedYear: 2024));

        result.Status.Should().Be(CreateBookStatus.Invalid);
        result.Errors.Should().ContainKeys("Isbn", "PriceTry");

        // Geçersiz istek veritabanına HİÇ gitmemeli.
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_WhenIsbnAlreadyExists_ReturnsDuplicateWithoutAdding()
    {
        var repository = new Mock<IBookRepository>();
        repository
            .Setup(r => r.ExistsByIsbnAsync("978-975-000-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new BookService(
            repository.Object, new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance);

        var result = await service.CreateAsync(
            new CreateBookRequest("978-975-000-001", "Yeni Kitap", "Yazar", 150m, 2025));

        result.Status.Should().Be(CreateBookStatus.DuplicateIsbn);
        repository.Verify(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_AddsAndReturnsTheBook()
    {
        var repository = new Mock<IBookRepository>();
        repository
            .Setup(r => r.ExistsByIsbnAsync("978-975-000-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        // Gerçek veritabanı kayıt sırasında Id atar; sahte repository bunu taklit ediyor.
        repository
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .Callback<Book, CancellationToken>((book, _) => book.Id = 42)
            .Returns(Task.CompletedTask);
        var service = new BookService(
            repository.Object, new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance);

        var result = await service.CreateAsync(
            new CreateBookRequest("978-975-000-001", "Kayıp Zaman", "Ada Yazar", 189.90m, 2024));

        result.Status.Should().Be(CreateBookStatus.Created);
        result.Book.Should().Be(new BookResponse(42, "978-975-000-001", "Kayıp Zaman", "Ada Yazar", 189.90m, 2024));
    }

    [Fact]
    public async Task GetByIdAsync_CalledTwice_ReadsFromRepositoryOnlyOnce()
    {
        var repository = new Mock<IBookRepository>();
        repository
            .Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book { Id = 7, Isbn = "978-975-000-007", Title = "Önbellek", Author = "Yazar", PriceTry = 100m });
        var service = new BookService(
            repository.Object, new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance);

        var first = await service.GetByIdAsync(7);
        var second = await service.GetByIdAsync(7);

        first!.Title.Should().Be("Önbellek");
        second.Should().Be(first);

        // İkinci okuma önbellekten geldi: repository yalnızca BİR kez çağrıldı.
        repository.Verify(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenBookIsMissing_ReturnsNullWithoutCachingTheMiss()
    {
        var repository = new Mock<IBookRepository>();
        repository
            .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);
        var service = new BookService(
            repository.Object, new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance);

        var first = await service.GetByIdAsync(99);
        var second = await service.GetByIdAsync(99);

        first.Should().BeNull();
        second.Should().BeNull();

        // "Yok" sonucu önbelleğe alınmadı: her seferinde repository'ye soruldu.
        repository.Verify(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task DeleteAsync_AfterBookWasCached_RemovesItFromCache()
    {
        var repository = new Mock<IBookRepository>();
        repository
            .Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book { Id = 7, Isbn = "978-975-000-007", Title = "Silinecek", Author = "Yazar", PriceTry = 100m });
        repository
            .Setup(r => r.DeleteAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new BookService(
            repository.Object, new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance);

        await service.GetByIdAsync(7);              // önbelleğe alındı
        var deleted = await service.DeleteAsync(7); // önbellekten atılmalı
        await service.GetByIdAsync(7);              // tekrar repository'ye gitmeli

        deleted.Should().BeTrue();
        repository.Verify(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
