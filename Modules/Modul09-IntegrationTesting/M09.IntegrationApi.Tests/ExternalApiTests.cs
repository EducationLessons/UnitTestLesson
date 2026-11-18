using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using M09.IntegrationApi.Domain;
using M09.IntegrationApi.Endpoints;
using M09.IntegrationApi.Tests.Infrastructure;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// KONU 07 — "Dış API'leri WireMock.Net ile simüle et"
///
/// WireMock.Net GERÇEK bir HTTP sunucusu başlatır. Bu sayede:
///   • istek eşleştirme (yol, sorgu, başlık, gövde),
///   • dinamik/şablonlu yanıtlar,
///   • HATA ve GECİKME enjeksiyonu,
///   • etkileşim sırası önemliyse SENARYO DURUMU
/// test edilebilir.
///
/// Handler'ı elle taklit etmekten farkı: burada HttpClient'ın TÜM davranışı
/// (DNS/soket hariç) gerçek çalışır — başlıklar, yeniden deneme, zaman aşımı dahil.
/// </summary>
[Collection(ApiCollection.Name)]
public class ExternalApiTests(BooksApiFactory factory) : IAsyncLifetime
{
    private HttpClient _client = null!;
    private int _bookId;

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        factory.CurrencyServer.Reset(); // Önceki testin kuralları sızmasın!

        await factory.SeedAsync(new Book
        {
            Isbn = "978-KUR-001", Title = "Fiyatlı Kitap", Author = "Yazar",
            PriceTry = 400m, PublishedYear = 2024,
        });

        await using var db = factory.CreateDbContext();
        _bookId = db.Books.Single(b => b.Isbn == "978-KUR-001").Id;

        _client = factory.CreateClient();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task PriceInCurrency_UsesRateFromExternalService()
    {
        // Arrange — dış servisin yanıtını programlıyoruz.
        factory.CurrencyServer
            .Given(Request.Create().WithPath("/rates/USD").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"currency":"USD","rate":40.0}"""));

        // Act
        var result = await _client.GetFromJsonAsync<PriceInCurrencyResponse>(
            $"/api/books/{_bookId}/price/USD");

        // Assert — 400 TL / 40 = 10 USD
        result!.Price.Should().Be(10m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public async Task PriceInCurrency_WhenRateIsUnknown_Returns400()
    {
        factory.CurrencyServer
            .Given(Request.Create().WithPath("/rates/XYZ").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(404));

        var response = await _client.GetAsync($"/api/books/{_bookId}/price/XYZ");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PriceInCurrency_WhenExternalServiceFails_Returns502()
    {
        // HATA ENJEKSİYONU: dış servis 500 dönüyor.
        // Uygulamanın bunu 502'ye çevirmesi bizim SÖZLEŞMEMİZ.
        factory.CurrencyServer
            .Given(Request.Create().WithPath("/rates/EUR").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(500));

        var response = await _client.GetAsync($"/api/books/{_bookId}/price/EUR");

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
    }

    [Fact]
    public async Task PriceInCurrency_SendsExpectedRequestToExternalService()
    {
        factory.CurrencyServer
            .Given(Request.Create().WithPath("/rates/GBP").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"currency":"GBP","rate":50.0}"""));

        await _client.GetAsync($"/api/books/{_bookId}/price/GBP");

        // WireMock, gelen istekleri KAYDEDER → giden isteğin doğruluğunu doğrulayabiliriz.
        var log = factory.CurrencyServer.LogEntries.Should().ContainSingle().Subject;
        log.RequestMessage!.Path.Should().Be("/rates/GBP");
        log.RequestMessage!.Method.Should().Be("GET");
    }

    [Fact]
    public async Task PriceInCurrency_WithSimulatedLatency_StillCompletes()
    {
        // GECİKME ENJEKSİYONU: yavaş servis senaryosu.
        // Zaman aşımı davranışını test etmek için gecikmeyi timeout'un üzerine çıkarırsınız.
        factory.CurrencyServer
            .Given(Request.Create().WithPath("/rates/CHF").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"currency":"CHF","rate":50.0}""")
                .WithDelay(TimeSpan.FromMilliseconds(200)));

        var result = await _client.GetFromJsonAsync<PriceInCurrencyResponse>(
            $"/api/books/{_bookId}/price/CHF");

        result!.Price.Should().Be(8m);
    }

    [Fact]
    public async Task ExternalService_CanModelStatefulScenarios()
    {
        // SENARYO DURUMU: etkileşim SIRASI önemliyse.
        // İlk çağrı 500, ikinci çağrı 200 → yeniden deneme mantığını test edebilirsiniz.
        const string scenario = "GeciciHata";

        factory.CurrencyServer
            .Given(Request.Create().WithPath("/rates/SEK").UsingGet())
            .InScenario(scenario)
            .WillSetStateTo("IlkDenemeYapildi")
            .RespondWith(Response.Create().WithStatusCode(500));

        factory.CurrencyServer
            .Given(Request.Create().WithPath("/rates/SEK").UsingGet())
            .InScenario(scenario)
            .WhenStateIs("IlkDenemeYapildi")
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"currency":"SEK","rate":4.0}"""));

        var first = await _client.GetAsync($"/api/books/{_bookId}/price/SEK");
        var second = await _client.GetFromJsonAsync<PriceInCurrencyResponse>(
            $"/api/books/{_bookId}/price/SEK");

        first.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        second!.Price.Should().Be(100m);
    }
}
