namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 09 — "Asenkron testler await edilmelidir"
///
///   ❌ async void  → çağıran tarafın bekleyebileceği bir Task yoktur. xUnit 2 bunu
///                    özel bir SynchronizationContext ile telafi eder; xUnit v3 ise
///                    async void testleri hiç kabul etmez. Bunu desteklemeyen
///                    araçlarda istisna kaybolabilir ve test yanlışlıkla geçebilir.
///   ✅ async Task  → xUnit tamamlanmayı bekler.
///
/// Ayrıca zaman, iptal (cancellation) ve eşzamanlılık AÇIKÇA kontrol edilmelidir;
/// Task.Delay ile "bekleyip umut etmek" kırılgan test üretir.
/// </summary>
public class AsyncTestTests
{
    private static async Task<int> LoadCountAsync(CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        return 42;
    }

    [Fact]
    public async Task LoadCountAsync_ReturnsValue()
    {
        // Act'ı await ediyoruz: sonucu ve olası istisnayı xUnit görür.
        var count = await LoadCountAsync();

        Assert.Equal(42, count);
    }

    [Fact]
    public async Task LoadCountAsync_WhenTokenIsCancelled_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LoadCountAsync(cts.Token));
    }

    [Fact]
    public async Task ParallelWork_CompletesWithinBoundedTimeout()
    {
        // "Sabit süre uyu" yerine GÖZLEMLENEBİLİR bir koşulu SINIRLI bir süreyle bekleyin.
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var tasks = Enumerable.Range(0, 8).Select(_ => LoadCountAsync(cts.Token));
        var results = await Task.WhenAll(tasks);

        Assert.All(results, value => Assert.Equal(42, value));
    }
}
