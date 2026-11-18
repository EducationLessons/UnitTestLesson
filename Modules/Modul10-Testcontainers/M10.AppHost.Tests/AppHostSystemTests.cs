using System.Net;
using System.Net.Http.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using FluentAssertions;

namespace M10.AppHost.Tests;

/// <summary>
/// KONU 07 — "Dağıtık uygulamaları .NET Aspire ile test et"
///
/// Testcontainers'ta container'ları test fixture'ında TEK TEK kuruyorduk.
/// Aspire.Hosting.Testing ise AppHost'un TAMAMINI başlatır: PostgreSQL, Redis,
/// API projesi ve aralarındaki bağlantı dizeleri — yerel geliştirmedeki ile AYNI grafik.
///
/// Bedeli: bu testler Testcontainers testlerinden YAVAŞTIR (her şey ayağa kalkar).
/// Bu yüzden "sistem testi" olarak etiketlenir ve SAYICA AZ tutulur.
///
/// Docker çalışıyor olmalıdır.
/// </summary>
[Trait("Kapsam", "Sistem")]
public class AppHostSystemTests(AppHostFixture fixture) : IClassFixture<AppHostFixture>
{
    [Fact]
    public async Task Api_IsHealthy_WithItsDependencies()
    {
        // Arrange
        using var client = fixture.App.CreateHttpClient("api");

        // Act
        var response = await client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreatedTicket_CanBeReadBack_ThroughTheWholeStack()
    {
        // Arrange — benzersiz iş anahtarı: paylaşılan AppHost'ta testler birbirini kirletmez.
        using var client = fixture.App.CreateHttpClient("api");
        var reference = $"DST-{Random.Shared.Next(1000, 9999)}";

        // Act — yazma PostgreSQL'e, ilk okuma veritabanından + Redis'e, gerçek HTTP üzerinden.
        var created = await client.PostAsJsonAsync("/api/tickets", new
        {
            reference,
            subject = "Aspire uçtan uca",
            customerEmail = "musteri@ornek.com",
            priority = 2,
            tags = new[] { "aspire" },
        });
        var read = await client.GetAsync($"/api/tickets/{reference}");

        // Assert
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        read.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await read.Content.ReadFromJsonAsync<TicketDto>();
        body!.Reference.Should().Be(reference);
        body.Subject.Should().Be("Aspire uçtan uca");
    }

    private sealed record TicketDto(string Reference, string Subject);
}

/// <summary>
/// AppHost PAHALIDIR: sınıf başına BİR KEZ başlatılır.
/// Başlatma ve sağlıklı olma beklemesi SINIRLI süreyle yapılır —
/// Docker imajı indirilemezse test sonsuza dek asılı kalmaz.
/// </summary>
public sealed class AppHostFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(3);

    public DistributedApplication App { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        using var cts = new CancellationTokenSource(StartupTimeout);

        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.M10_AppHost>(cts.Token);

        App = await builder.BuildAsync(cts.Token);
        await App.StartAsync(cts.Token);

        // Gözlemlenebilir koşul: API'nin /health kontrolü geçene kadar bekle.
        // AppHost'taki WaitFor sayesinde API ancak PostgreSQL ve Redis hazırken başlar.
        await App.ResourceNotifications
            .WaitForResourceHealthyAsync("api", cts.Token);
    }

    public async Task DisposeAsync()
    {
        if (App is not null)
        {
            await App.DisposeAsync();
        }
    }
}
