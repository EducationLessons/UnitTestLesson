using System.Collections.Concurrent;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 03 — "xUnit yaşam döngüsü"
///
/// xUnit HER TEST İÇİN test sınıfından YENİ BİR ÖRNEK oluşturur.
/// Bu, testler arasında sızıntı olmamasını garantiler ve [SetUp]/[TearDown]
/// gibi ayrı niteliklere ihtiyaç bırakmaz:
///
///   • Senkron yaşam döngüsü: Constructor → test metodu → Dispose
///   • Asenkron yaşam döngüsü: Constructor → InitializeAsync → test metodu
///     → DisposeAsync
///
/// Test metotlarının (ör. FirstTest ve SecondTest) kendi aralarındaki çalışma
/// sırası garanti edilmez.
///
/// Aşağıdaki iki test aynı alanı (_counter) artırıyor. Yine de ikisi de
/// 1 değerini görüyor — çünkü her biri KENDİ örneğinde çalışıyor.
///
/// ÇALIŞMA SIRASI (her test için, yeni bir örnekle):
///   1. Constructor            (_counter = 0)
///   2. Test metodu            (FirstTest_... veya SecondTest_...)
///   3. Dispose()
/// Bu sıra her test için ayrı ayrı tekrarlanır; hangi testin önce çalışacağı
/// garanti edilmez.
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
        // Her test için yeni örnek oluşturulurken ilk çalışan metottur.
        _counter = 0;
    }

    public void Dispose()
    {
        // Test metodu tamamlandıktan sonra çalışır.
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
///
/// ÇALIŞMA SIRASI:
///   1. Constructor            (burada tanımlı değil, varsayılan çalışır)
///   2. InitializeAsync()      (_connectionState = "Open")
///   3. Test metodu            (Test_RunsAfterAsyncInitialization)
///   4. DisposeAsync()         (_connectionState = "Closed")
/// Sınıf hem IDisposable hem IAsyncLifetime uygularsa: DisposeAsync önce,
/// Dispose sonra çalışır.
/// </summary>
public class AsyncLifecycleTests : IAsyncLifetime
{
    private string? _connectionState;

    public async Task InitializeAsync()
    {
        // Constructor'dan sonra, test metodu başlamadan önce çalışır.
        await Task.Delay(1);
        _connectionState = "Open";
    }

    public async Task DisposeAsync()
    {
        // Test metodu tamamlandıktan sonra çalışır.
        await Task.Delay(1);
        _connectionState = "Closed";
    }

    [Fact]
    public void Test_RunsAfterAsyncInitialization()
    {
        Assert.Equal("Open", _connectionState);
    }
}