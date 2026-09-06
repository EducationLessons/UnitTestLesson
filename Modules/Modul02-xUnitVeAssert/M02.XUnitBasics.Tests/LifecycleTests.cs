using System.Collections.Concurrent;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 03 — "xUnit yaşam döngüsü"
///
/// xUnit HER TEST İÇİN test sınıfından YENİ BİR ÖRNEK oluşturur.
/// Bu, testler arasında sızıntı olmamasını garantiler ve [SetUp]/[TearDown]
/// gibi ayrı niteliklere ihtiyaç bırakmaz:
///
///   • Constructor      → senkron kurulum (her testten önce)
///   • IDisposable      → senkron temizlik (her testten sonra)
///   • IAsyncLifetime   → asenkron kurulum/temizlik
///
/// Aşağıdaki iki test aynı alanı (_counter) artırıyor. Yine de ikisi de
/// 1 değerini görüyor — çünkü her biri KENDİ örneğinde çalışıyor.
/// </summary>
public class LifecycleTests : IDisposable
{
    // Sınıf ÖRNEĞİNE ait alan: her test için sıfırlanır.
    private int _counter;

    // static alan TÜM testler arasında paylaşılır — bu yüzden temizlik izlerini
    // burada topluyoruz (gerçek testlerde static durumdan kaçının!).
    private static readonly ConcurrentBag<string> DisposeLog = [];

    public LifecycleTests()
    {
        // Constructor her testten ÖNCE çalışır.
        _counter = 0;
    }

    public void Dispose()
    {
        // Dispose her testten SONRA çalışır.
        DisposeLog.Add(nameof(LifecycleTests));
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void FirstTest_SeesFreshInstance()
    {
        _counter++;
        Assert.Equal(1, _counter);
    }

    [Fact]
    public void SecondTest_AlsoSeesFreshInstance()
    {
        _counter++;
        Assert.Equal(1, _counter);
    }
}

/// <summary>
/// Asenkron kurulum/temizlik gerektiğinde IAsyncLifetime kullanılır.
/// (Gerçek hayatta: container başlatmak, veritabanı migrasyonu, dosya açmak...)
/// </summary>
public class AsyncLifecycleTests : IAsyncLifetime
{
    private string? _connectionState;

    public async Task InitializeAsync()
    {
        // Asenkron "bağlantı açma" benzetmesi.
        await Task.Delay(1);
        _connectionState = "Open";
    }

    public async Task DisposeAsync()
    {
        await Task.Delay(1);
        _connectionState = "Closed";
    }

    [Fact]
    public void Test_RunsAfterAsyncInitialization()
    {
        Assert.Equal("Open", _connectionState);
    }
}
