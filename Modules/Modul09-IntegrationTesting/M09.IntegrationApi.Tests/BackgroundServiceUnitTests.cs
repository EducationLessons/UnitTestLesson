using FluentAssertions;
using M09.IntegrationApi.Background;
using M09.IntegrationApi.Data;
using M09.IntegrationApi.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// KONU 08 — "Arka plan servislerini iki seviyede test et" (1. seviye: UNIT)
///
/// Döngüyü ince tutup işi ayrı bir servise çıkardığımız için:
///   • İŞİ (ExpiredReservationCleaner) host olmadan, tek çalıştırma olarak test ederiz,
///   • DÖNGÜYÜ (ReservationCleanupService) sahte bir cleaner ile test ederiz.
///
/// Zamanı FakeTimeProvider SÜRER: "1 dakika geçti" demek için 1 dakika beklemeyiz,
/// Advance(...) çağırırız. Test milisaniyeler sürer ve her seferinde aynı sonucu verir.
/// </summary>
public class BackgroundServiceUnitTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 3, 14, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(Start);
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public BackgroundServiceUnitTests() => _connection.Open();

    public void Dispose() => _connection.Dispose();

    // --- İş: tek çalıştırmanın sonucu -------------------------------------

    [Fact]
    public async Task CleanAsync_RemovesExpiredReservations_AndKeepsActiveOnes()
    {
        // Arrange
        await using var db = CreateDb();
        db.Reservations.AddRange(
            Reservation("gecmis@ornek.com", expiresAt: Start.AddMinutes(-5)),
            Reservation("aktif@ornek.com", expiresAt: Start.AddMinutes(30)));
        await db.SaveChangesAsync();

        var cleaner = new ExpiredReservationCleaner(db, _clock);

        // Act
        var removed = await cleaner.CleanAsync(CancellationToken.None);

        // Assert
        removed.Should().Be(1);
        (await db.Reservations.Select(r => r.CustomerEmail).ToListAsync())
            .Should().Equal("aktif@ornek.com");
    }

    [Fact]
    public async Task CleanAsync_ReservationExpiringExactlyNow_IsRemoved()
    {
        // Arrange — SINIR: süre "tam şimdi" doluyor.
        await using var db = CreateDb();
        db.Reservations.Add(Reservation("sinir@ornek.com", expiresAt: Start.AddMinutes(10)));
        await db.SaveChangesAsync();

        var cleaner = new ExpiredReservationCleaner(db, _clock);

        // Act — saati tam sınıra getiriyoruz; gerçek saatle bu testi yazmak imkânsıza yakındır.
        _clock.Advance(TimeSpan.FromMinutes(10));
        var removed = await cleaner.CleanAsync(CancellationToken.None);

        // Assert
        removed.Should().Be(1);
    }

    // --- Döngü: zamanlama -------------------------------------------------

    [Fact]
    public async Task Service_RunsExactlyOnce_WhenOneIntervalElapses()
    {
        // Arrange
        var cleaner = new SignallingCleaner();
        using var service = CreateService(cleaner, out var status);
        await service.StartAsync(CancellationToken.None);

        // Act — aralık dolmadan: timer TETİKLENMEZ (FakeTimeProvider senkron çalışır).
        _clock.Advance(ReservationCleanupService.Interval - TimeSpan.FromSeconds(1));
        cleaner.Calls.Should().Be(0);

        // Kalan 1 saniye: timer tetiklenir.
        _clock.Advance(TimeSpan.FromSeconds(1));

        // Assert — gözlemlenebilir koşul + SINIRLI bekleme (Thread.Sleep yok).
        await cleaner.FirstCall.WaitAsync(TimeSpan.FromSeconds(5));
        cleaner.Calls.Should().Be(1);

        await service.StopAsync(CancellationToken.None);
        status.CompletedRuns.Should().Be(1);
        status.LastRunAtUtc.Should().Be(Start + ReservationCleanupService.Interval);
    }

    [Fact]
    public async Task Service_WithoutTimeAdvancing_NeverRuns()
    {
        // Arrange
        var cleaner = new SignallingCleaner();
        using var service = CreateService(cleaner, out _);

        // Act
        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        // Assert — gerçek saat ne kadar ilerlerse ilerlesin, test saati durdu.
        cleaner.Calls.Should().Be(0);
    }

    // --- yardımcılar ------------------------------------------------------

    private AppDbContext CreateDb()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        db.Database.EnsureCreated();
        return db;
    }

    private ReservationCleanupService CreateService(IReservationCleaner cleaner, out ReservationCleanupStatus status)
    {
        var services = new ServiceCollection()
            .AddSingleton(cleaner)
            .BuildServiceProvider();

        status = new ReservationCleanupStatus();
        return new ReservationCleanupService(
            services.GetRequiredService<IServiceScopeFactory>(),
            _clock,
            status,
            NullLogger<ReservationCleanupService>.Instance);
    }

    private static BookReservation Reservation(string email, DateTimeOffset expiresAt) =>
        new() { BookId = 1, CustomerEmail = email, ExpiresAtUtc = expiresAt };

    /// <summary>Çağrıldığını haber veren sahte iterasyon (spy).</summary>
    private sealed class SignallingCleaner : IReservationCleaner
    {
        private readonly TaskCompletionSource _firstCall = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _calls;

        public int Calls => Volatile.Read(ref _calls);

        public Task FirstCall => _firstCall.Task;

        public Task<int> CleanAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            _firstCall.TrySetResult();
            return Task.FromResult(0);
        }
    }
}
