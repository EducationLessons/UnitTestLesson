using M09.IntegrationApi.Domain;
using M09.IntegrationApi.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace M09.IntegrationApi.E2E.Tests;

/// <summary>
/// KONU 10 — "Playwright ile uçtan uca testler"
///
/// Piramidin TEPESİ: az sayıda, sadece kritik kullanıcı yolculukları.
/// Kanıtlanan zincir: tarayıcı → HTML/JS → HTTP → routing → EF Core → SQL → geri.
///
/// Kurallar:
///   • Locator'lar kullanıcının gördüğüne bağlı: rol + erişilebilir ad, etiket, data-testid.
///     CSS seçicisi yok → tasarım değişince test kırılmaz.
///   • Expect(...) otomatik bekler (varsayılan 5 sn). Thread.Sleep / Task.Delay YOK.
///   • Başarısız testin izi (trace) bin/.../playwright-traces altına yazılır:
///     <c>pwsh bin/Debug/net10.0/playwright.ps1 show-trace &lt;dosya.zip&gt;</c>
///     veya https://trace.playwright.dev üzerinden açılır.
/// </summary>
[Collection(E2ECollection.Name)]
[Trait("Kapsam", "E2E")]
public class BookCatalogJourneyTests(BooksAppServer app) : PageTest
{
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = app.BaseUrl,
        Locale = "tr-TR",
    };

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await app.ResetDatabaseAsync();
        await Context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true, Sources = true });
    }

    public override async Task DisposeAsync()
    {
        // İz yalnızca test BAŞARISIZSA saklanır; yeşil testler disk doldurmaz.
        await Context.Tracing.StopAsync(new()
        {
            Path = TestOk
                ? null
                : Path.Combine(AppContext.BaseDirectory, "playwright-traces", $"{GetType().Name}-{Guid.NewGuid():N}.zip"),
        });
        await base.DisposeAsync();
    }

    [Fact]
    public async Task HomePage_ListsTheBooksInTheCatalog()
    {
        // Arrange
        await app.SeedAsync(
            new Book { Isbn = "978-1", Title = "Refactoring", Author = "Martin Fowler", PriceTry = 900m, PublishedYear = 2018 },
            new Book { Isbn = "978-2", Title = "Clean Code", Author = "Robert C. Martin", PriceTry = 750m, PublishedYear = 2008 });

        // Act
        await Page.GotoAsync("/");

        // Assert
        await Expect(Page.GetByTestId("book-row")).ToHaveCountAsync(2);
        await Expect(Page.GetByTestId("book-count")).ToHaveTextAsync("2");
    }

    [Fact]
    public async Task Customer_CanAddABook_AndSeeItInTheList()
    {
        await Page.GotoAsync("/");

        await Page.GetByLabel("ISBN").FillAsync("978-3");
        await Page.GetByLabel("Başlık").FillAsync("Domain-Driven Design");
        await Page.GetByLabel("Yazar").FillAsync("Eric Evans");
        await Page.GetByLabel("Fiyat (TL)").FillAsync("1200");
        await Page.GetByLabel("Yayın yılı").FillAsync("2003");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Kitap ekle" }).ClickAsync();

        await Expect(Page.GetByTestId("book-row"))
            .ToHaveTextAsync("Domain-Driven Design — Eric Evans (978-3)");
    }

    [Fact]
    public async Task AddingADuplicateIsbn_ShowsTheConflictMessage()
    {
        // Arrange — aynı ISBN zaten kayıtlı.
        await app.SeedAsync(
            new Book { Isbn = "978-4", Title = "Mevcut Kitap", Author = "Yazar", PriceTry = 100m, PublishedYear = 2020 });
        await Page.GotoAsync("/");

        // Act
        await Page.GetByLabel("ISBN").FillAsync("978-4");
        await Page.GetByLabel("Başlık").FillAsync("Başka Kitap");
        await Page.GetByLabel("Yazar").FillAsync("Başka Yazar");
        await Page.GetByLabel("Fiyat (TL)").FillAsync("200");
        await Page.GetByLabel("Yayın yılı").FillAsync("2021");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Kitap ekle" }).ClickAsync();

        // Assert — kullanıcı sunucunun 409 mesajını GÖRÜR; liste değişmez.
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("zaten kayıtlı");
        await Expect(Page.GetByTestId("book-row")).ToHaveCountAsync(1);
    }
}
