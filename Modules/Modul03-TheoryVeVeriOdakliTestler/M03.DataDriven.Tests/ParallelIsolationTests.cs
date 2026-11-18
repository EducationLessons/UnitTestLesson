using System.Collections.Concurrent;
using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 08 — "Paralel testler gerçek izolasyon ister"
///
/// xUnit, FARKLI test sınıflarını (koleksiyonlarını) varsayılan olarak PARALEL çalıştırır.
/// Bu bir sorun değil, bir TEŞHİS ARACIDIR: paralellikte kırılan test,
/// gizli paylaşılan durumunuz olduğunu söyler.
///
/// İzolasyon kuralları:
///   • static mutable alan kullanmayın,
///   • her teste BENZERSİZ veri/kaynak verin (id, dosya adı, kuyruk adı),
///   • paralelliği kapatmak SON çare olmalı ve dar kapsamlı yapılmalıdır.
/// </summary>
public class ParallelIsolationTests
{
    // ✅ DOĞRU: her test kendi verisini üretir.
    [Theory]
    [InlineData(ShippingZone.Local)]
    [InlineData(ShippingZone.Domestic)]
    [InlineData(ShippingZone.International)]
    public void Calculate_IsThreadSafeBecauseItIsPure(ShippingZone zone)
    {
        var results = new ConcurrentBag<decimal>();

        Parallel.For(0, 100, _ =>
            results.Add(ShippingCalculator.Calculate(500m, 2.0, zone)));

        // Saf fonksiyon: 100 paralel çağrı da aynı sonucu verir.
        Assert.Single(results.Distinct());
    }

    [Fact]
    public void UniqueResourcePerTest_PreventsCollisions()
    {
        // Dosya/kuyruk/tablo adı gibi kaynaklar için BENZERSİZ ad üretin.
        var uniqueKey = $"siparis-{Guid.NewGuid():N}";

        Assert.StartsWith("siparis-", uniqueKey);
        Assert.Equal(8 + 32, uniqueKey.Length);
    }
}

/// <summary>
/// Paralelliği DAR kapsamda kapatmanın yolu: sınıfları aynı koleksiyona koymak.
/// Aynı koleksiyondaki sınıflar birbirine paralel çalışmaz.
/// Bunu yalnızca sınır gerçekten izole edilemiyorsa yapın (örn. tek bir port).
/// </summary>
[CollectionDefinition("Seri Calisan Testler", DisableParallelization = true)]
public sealed class SerialCollection;

[Collection("Seri Calisan Testler")]
public class SerialResourceTests
{
    private static int _sharedCounter;

    [Fact]
    public void First_IncrementsSharedCounter()
    {
        Interlocked.Increment(ref _sharedCounter);
        Assert.True(_sharedCounter >= 1);
    }

    [Fact]
    public void Second_AlsoIncrementsSharedCounter()
    {
        Interlocked.Increment(ref _sharedCounter);
        Assert.True(_sharedCounter >= 1);
    }
}
