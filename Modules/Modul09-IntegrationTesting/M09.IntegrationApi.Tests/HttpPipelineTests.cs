using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using M09.IntegrationApi.Domain;
using M09.IntegrationApi.Endpoints;
using M09.IntegrationApi.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// KONU 01–03 — "Entegrasyon testi GERÇEK bir sınırı geçer",
///              "Unit–integration sınırını tanımla",
///              "WebApplicationFactory API'yi bellekte ayağa kaldırır"
///
/// Bu testler istekleri UYGULAMANIN TAMAMINDAN geçirir:
/// routing → model binding → yetkilendirme → uç nokta → EF Core → JSON serileştirme.
///
/// Unit testte bunların HİÇBİRİ çalışmaz. İşte "gerçek sınır" farkı budur.
/// </summary>
[Collection(ApiCollection.Name)]
public class HttpPipelineTests(BooksApiFactory factory) : IAsyncLifetime
{
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        // Her testten önce TEMİZ durum → sıra bağımsızlığı.
        await factory.ResetDatabaseAsync();
        _client = factory.CreateClient();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetBooks_WhenEmpty_ReturnsEmptyArray()
    {
        var books = await _client.GetFromJsonAsync<List<BookResponse>>("/api/books");

        books.Should().BeEmpty();
    }

    [Fact]
    public async Task PostBook_ThenGetById_RoundTripsThroughTheRealPipeline()
    {
        // Act 1 — POST
        var response = await _client.PostAsJsonAsync("/api/books", new CreateBookRequest(
            "978-975-000-001", "Kayıp Zaman", "Ada Yazar", 189.90m, 2024));

        // 201 + Location başlığı sözleşmenin parçasıdır.
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var created = await response.Content.ReadFromJsonAsync<BookResponse>();
        created!.Id.Should().BeGreaterThan(0);

        // Act 2 — GET (gerçek routing + gerçek EF sorgusu)
        var fetched = await _client.GetFromJsonAsync<BookResponse>($"/api/books/{created.Id}");

        // JSON serileştirme/deserileştirme de test kapsamında:
        // decimal'in bozulmadan gidip geldiğini görüyoruz.
        fetched!.Title.Should().Be("Kayıp Zaman");
        fetched.PriceTry.Should().Be(189.90m);
    }

    [Fact]
    public async Task GetBook_WhenMissing_Returns404()
    {
        var response = await _client.GetAsync("/api/books/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PostBook_WithInvalidPayload_Returns400WithProblemDetails()
    {
        var response = await _client.PostAsJsonAsync("/api/books", new CreateBookRequest(
            Isbn: "", Title: "Başlık", Author: "Yazar", PriceTry: -5m, PublishedYear: 2024));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem!.Errors.Should().ContainKeys("Isbn", "PriceTry");
    }

    [Fact]
    public async Task PostBook_WithDuplicateIsbn_Returns409()
    {
        await factory.SeedAsync(new Book
        {
            Isbn = "978-975-000-002", Title = "Var Olan", Author = "Yazar",
            PriceTry = 100m, PublishedYear = 2020,
        });

        var response = await _client.PostAsJsonAsync("/api/books", new CreateBookRequest(
            "978-975-000-002", "Yeni Kitap", "Başka Yazar", 150m, 2025));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task DeleteBook_WithoutAuthentication_Returns401()
    {
        // GERÇEK yetkilendirme middleware'i çalışıyor — unit testte bunu göremezdik.
        var response = await _client.DeleteAsync("/api/books/1");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteBook_WithWrongRole_Returns403()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Reader");

        var response = await client.DeleteAsync("/api/books/1");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteBook_AsAdmin_Returns204()
    {
        await factory.SeedAsync(new Book
        {
            Isbn = "978-975-000-003", Title = "Silinecek", Author = "Yazar",
            PriceTry = 50m, PublishedYear = 2019,
        });

        await using var db = factory.CreateDbContext();
        var id = db.Books.Single(b => b.Isbn == "978-975-000-003").Id;

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Admin");

        var response = await client.DeleteAsync($"/api/books/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
