using System.Diagnostics;
using System.Net.Http.Json;
using FluentAssertions;
using M09.IntegrationApi.Background;
using M09.IntegrationApi.Domain;
using M09.IntegrationApi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// KONU 08 — "Arka plan servislerini iki seviyede test et" (2. seviye: HOST)
///
/// Unit testler işi ve zamanlamayı kanıtladı. Burada kanıtlanan:
///   • servis GERÇEK Program.cs'te kayıtlı ve host ile birlikte başlıyor,
///   • DI kapsamı (scope), EF Core ve gerçek SQL birlikte çalışıyor,
///   • uygulama kapanırken servis iptali dinliyor (graceful shutdown).
///
/// Bekleme kuralı: "biraz bekle" YOK. Gözlemlenebilir bir koşul
/// (/health/reservation-cleanup) SINIRLI bir süre boyunca sorgulanır.
/// </summary>
[Collection(ApiCollection.Name)]
public class BackgroundServiceIntegrationTests(BooksApiFactory factory) : IAsyncLifetime
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        _client = factory.CreateClient(); // host (ve arka plan servisi) burada başlar
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task HostedService_RemovesExpiredReservations_WhenTheIntervalElapses()
    {
        // Arrange — saat, host'un kullandığı FakeTimeProvider'dan okunur.
        var now = factory.Clock.GetUtcNow();
        await using (var db = factory.CreateDbContext())
        {
            db.Reservations.AddRange(
                new BookReservation { BookId = 1, CustomerEmail = "gecmis@ornek.com", ExpiresAtUtc = now.AddSeconds(30) },
                new BookReservation { BookId = 1, CustomerEmail = "aktif@ornek.com", ExpiresAtUtc = now.AddHours(1) });
            await db.SaveChangesAsync();
        }

        var runsBefore = (await GetStatusAsync()).CompletedRuns;

        // Act — bir aralık ileri sar: timer host içinde tetiklenir.
        factory.Clock.Advance(ReservationCleanupService.Interval);

        // Assert — servis bir tur tamamlayana kadar (en fazla 5 sn) dışarıdan sor.
        var status = await EventuallyAsync(
            GetStatusAsync, s => s.CompletedRuns > runsBefore, Timeout);

        status.LastRemovedCount.Should().Be(1);
        await using (var db = factory.CreateDbContext())
        {
            (await db.Reservations.Select(r => r.CustomerEmail).ToListAsync())
                .Should().Equal("aktif@ornek.com");
        }
    }

    [Fact]
    public async Task StopAsync_CancelsALongRunningIteration_InsteadOfHangingShutdown()
    {
        // Arrange — iptal edilene kadar bitmeyen bir iterasyonla minimal bir host.
        var cleaner = new HangingCleaner();
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider();

        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton<TimeProvider>(clock);
        builder.Services.AddSingleton<IReservationCleaner>(cleaner);
        builder.Services.AddSingleton<ReservationCleanupStatus>();
        builder.Services.AddHostedService<ReservationCleanupService>();
        using var host = builder.Build();

        await host.StartAsync();
        clock.Advance(ReservationCleanupService.Interval);
        await cleaner.Started.WaitAsync(Timeout); // iterasyon gerçekten çalışıyor

        // Act — kapanışa 5 saniye süre veriyoruz.
        var stopwatch = Stopwatch.StartNew();
        using var shutdownBudget = new CancellationTokenSource(Timeout);
        await host.StopAsync(shutdownBudget.Token);

        // Assert — iterasyon iptali GÖRDÜ ve kapanış bütçenin çok altında bitti.
        cleaner.ObservedCancellation.Should().BeTrue();
        stopwatch.Elapsed.Should().BeLessThan(Timeout);
    }

    // --- yardımcılar ------------------------------------------------------

    private async Task<ReservationCleanupStatusResponse> GetStatusAsync() =>
        (await _client.GetFromJsonAsync<ReservationCleanupStatusResponse>("/health/reservation-cleanup"))!;

    /// <summary>
    /// Koşul sağlanana kadar KISA aralıklarla sorar; süre dolarsa açıklayıcı hata verir.
    /// Sabit bir Task.Delay(2000)'den farkı: hızlı makinede hemen biter,
    /// yavaş makinede yanlış alarm vermez, ve sonsuza kadar asılı kalmaz.
    /// </summary>
    private static async Task<T> EventuallyAsync<T>(Func<Task<T>> probe, Func<T, bool> condition, TimeSpan timeout)
    {
        var deadline = Stopwatch.StartNew();
        while (true)
        {
            var value = await probe();
            if (condition(value))
            {
                return value;
            }

            if (deadline.Elapsed > timeout)
            {
                throw new TimeoutException($"Koşul {timeout.TotalSeconds} sn içinde sağlanmadı. Son değer: {value}");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(25));
        }
    }

    /// <summary>İptal edilene kadar süren iterasyon: kapanış davranışını sınar.</summary>
    private sealed class HangingCleaner : IReservationCleaner
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Started => _started.Task;

        public bool ObservedCancellation { get; private set; }

        public async Task<int> CleanAsync(CancellationToken cancellationToken)
        {
            _started.TrySetResult();
            try
            {
                await Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, cancellationToken);
                return 0;
            }
            catch (OperationCanceledException)
            {
                ObservedCancellation = true;
                throw;
            }
        }
    }
}
