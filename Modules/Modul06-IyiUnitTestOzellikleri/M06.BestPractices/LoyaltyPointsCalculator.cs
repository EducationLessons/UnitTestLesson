namespace M06.BestPractices;

/// <summary>Müşteri seviyesi.</summary>
public enum MemberTier { Standard = 0, Silver = 1, Gold = 2 }

/// <summary>
/// Sadakat puanı hesaplayıcı.
///
/// Bu sınıf KAPSAM (coverage) ve MUTASYON TESTİ derslerinin ana örneğidir:
/// birden fazla dal (branch) ve sınır (boundary) içerir. %100 satır kapsamı
/// almak kolaydır — ama davranışı gerçekten korumak için sınırları
/// tek tek örneklemek gerekir.
/// </summary>
public static class LoyaltyPointsCalculator
{
    /// <summary>Puan kazanmaya başlamak için gereken minimum harcama.</summary>
    public const decimal MinimumSpend = 100m;

    /// <summary>Tek seferde kazanılabilecek en yüksek puan.</summary>
    public const int MaximumPoints = 5_000;

    /// <summary>
    /// Kurallar:
    ///   • 100 TL altı harcama puan kazandırmaz.
    ///   • Her 10 TL = 1 puan.
    ///   • Silver %25, Gold %50 bonus alır.
    ///   • Kampanya günlerinde puan 2 katına çıkar.
    ///   • Toplam puan 5000'i geçemez.
    /// </summary>
    public static int Calculate(decimal amountSpent, MemberTier tier, bool isCampaignDay)
    {
        if (amountSpent < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountSpent), "Harcama negatif olamaz.");
        }

        // Sınır: 100 TL DAHİL değil, harcamanın 100'e EŞİT VEYA BÜYÜK olması gerekir.
        if (amountSpent < MinimumSpend)
        {
            return 0;
        }

        var basePoints = (int)(amountSpent / 10m);

        var multiplier = tier switch
        {
            MemberTier.Gold => 1.50m,
            MemberTier.Silver => 1.25m,
            _ => 1.00m,
        };

        if (isCampaignDay)
        {
            multiplier *= 2m;
        }

        var points = (int)(basePoints * multiplier);

        return Math.Min(points, MaximumPoints);
    }
}
