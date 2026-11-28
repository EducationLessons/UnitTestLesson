namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 1 — REGRESYON KORUMASI için test edilecek kod. Testi: aynı klasördeki 02 numaralı dosya.
///
/// Kural: 100 TL ve üzeri harcama, her 10 TL için 1 puan kazandırır.
/// 100 TL altı harcama puan kazandırmaz.
/// </summary>
public static class PointsCalculator
{
    public const decimal MinimumSpend = 100m;

    public static int Calculate(decimal amountSpent)
    {
        if (amountSpent < MinimumSpend)
        {
            return 0;
        }

        return (int)(amountSpent / 10m);
    }
}

/// <summary>
/// Aynı hesaplayıcının HATALI sürümü: bir geliştirici eşik kontrolünü
/// yanlış yazmış. Tam 100 TL harcayan müşteri artık puan kazanamıyor.
///
/// Bu sınıf yalnızca ders içindir: "hangi test bu hatayı yakalar?" sorusunu
/// somut olarak göstermek için var.
/// </summary>
public static class BuggyPointsCalculator
{
    public static int Calculate(decimal amountSpent)
    {
        if (amountSpent <= PointsCalculator.MinimumSpend) // ❌ doğrusu: <
        {
            return 0;
        }

        return (int)(amountSpent / 10m);
    }
}
