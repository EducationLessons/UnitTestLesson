using M09.IntegrationApi.Data;
using Microsoft.EntityFrameworkCore;

namespace M09.IntegrationApi.Background;

/// <summary>
/// KONU 08 — "Arka plan servislerini iki seviyede test et"
///
/// Tek bir temizlik ÇALIŞMASI (iterasyonu). Döngüden ayrıldığı için
/// arka plan servisi olmadan, tek başına test edilebilir.
/// </summary>
public interface IReservationCleaner
{
    /// <summary>Süresi dolan ayırmaları siler ve silinen kayıt sayısını döner.</summary>
    Task<int> CleanAsync(CancellationToken cancellationToken);
}

/// <summary>
/// İş mantığı burada: "şimdi" bilgisini <see cref="TimeProvider"/>'dan alır.
/// DateTime.UtcNow kullansaydık, testte süresi dolmuş bir ayırma yaratmak için
/// gerçekten BEKLEMEK zorunda kalırdık.
/// </summary>
public sealed class ExpiredReservationCleaner(AppDbContext db, TimeProvider timeProvider) : IReservationCleaner
{
    public Task<int> CleanAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        // Sınır kuralı: ExpiresAtUtc == now olan ayırma da SÜRESİ DOLMUŞ sayılır.
        return db.Reservations
            .Where(r => r.ExpiresAtUtc <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }
}

/// <summary>
/// Servisin son çalışmalarını DIŞARIDAN gözlemlenebilir kılar
/// (<c>GET /health/reservation-cleanup</c>). Operasyon ekibi için faydalıdır;
/// entegrasyon testi de "temizlik çalıştı mı?" sorusunu buradan, sabit bekleme
/// yapmadan sorar.
/// </summary>
public sealed class ReservationCleanupStatus
{
    private int _completedRuns;

    public int CompletedRuns => Volatile.Read(ref _completedRuns);

    public int LastRemovedCount { get; private set; }

    public DateTimeOffset? LastRunAtUtc { get; private set; }

    public void RecordRun(int removedCount, DateTimeOffset runAtUtc)
    {
        LastRemovedCount = removedCount;
        LastRunAtUtc = runAtUtc;
        Interlocked.Increment(ref _completedRuns); // en son: okuyan taraf tutarlı veriyi görsün
    }
}

public sealed record ReservationCleanupStatusResponse(int CompletedRuns, int LastRemovedCount, DateTimeOffset? LastRunAtUtc);

/// <summary>
/// Döngü İNCE tutulur: sadece zamanlama + kapsam (scope) açma + iterasyonu çağırma.
///
/// <see cref="PeriodicTimer"/> bir <see cref="TimeProvider"/> alır. Testte
/// FakeTimeProvider verildiğinde, zaman ancak test "Advance" dediğinde ilerler —
/// Task.Delay ile saniyelerce beklemeye gerek kalmaz.
/// </summary>
public sealed class ReservationCleanupService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ReservationCleanupStatus status,
    ILogger<ReservationCleanupService> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private PeriodicTimer? _timer;

    /// <summary>
    /// Timer BURADA, StartAsync dönmeden önce kurulur — ExecuteAsync içinde değil.
    ///
    /// Neden? .NET 10'dan itibaren BackgroundService, ExecuteAsync'i arka plan
    /// iş parçacığında başlatır. Timer orada kurulsaydı, "host başladı" ile
    /// "timer kuruldu" arasında bir yarış (race) olurdu: test saati ilerletip
    /// timer'dan ÖNCE davransa tik hiç gelmez ve test ARA SIRA düşerdi (flaky).
    /// Böylece zamanlama, host'un başladığı andan itibaren deterministiktir.
    /// </summary>
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new PeriodicTimer(Interval, timeProvider);
        return base.StartAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _timer?.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var timer = _timer ?? throw new InvalidOperationException("Servis StartAsync ile başlatılmalı.");

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var cleaner = scope.ServiceProvider.GetRequiredService<IReservationCleaner>();

                var removed = await cleaner.CleanAsync(stoppingToken);
                status.RecordRun(removed, timeProvider.GetUtcNow());
                logger.LogInformation("Süresi dolan {Count} ayırma silindi.", removed);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Uygulama kapanıyor: iptal BEKLENEN bir durumdur, hata değildir.
        }
    }
}
