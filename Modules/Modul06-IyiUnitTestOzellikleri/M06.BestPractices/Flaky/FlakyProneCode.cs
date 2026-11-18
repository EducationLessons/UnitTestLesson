using System.Globalization;

namespace M06.BestPractices.Flaky;

/// <summary>
/// KONU 05 — "Kararsız (flaky) testleri teşhis et — asla yeniden deneyerek yeşile çevirme"
///
/// Bu dosyadaki üç sınıf, kararsız testlerin en sık üç kök nedenine karşı
/// TASARIMLA korunur: zaman dışarıdan verilir (TimeProvider), kültür açıkça
/// verilir (CultureInfo), rastgelelik dışarıdan verilir (Random).
///
/// Karşılaştırma için "kararsız" sürümler yorum olarak duruyor; testleri
/// <c>FlakyTestDiagnosisTests</c> içinde.
/// </summary>
public sealed class CampaignWindow(DateTimeOffset startsAt, DateTimeOffset endsAt, TimeProvider time)
{
    // KARARSIZ SÜRÜM (yapmayın):
    //   public bool IsOpen => DateTime.Now >= startsAt.LocalDateTime && DateTime.Now < endsAt.LocalDateTime;
    // Sonuç; testin ÇALIŞTIĞI ana, makinenin SAAT DİLİMİNE ve yaz saatine bağlıdır.
    // Gece yarısına yakın çalışan bir CI işi bir gün geçer, ertesi gün kırılır.
    public bool IsOpen
    {
        get
        {
            var now = time.GetUtcNow();
            return now >= startsAt && now < endsAt;
        }
    }
}

/// <summary>
/// Kültüre duyarlı fiyat etiketi.
///
/// KARARSIZ SÜRÜM (yapmayın):
///   public static string Format(decimal amount) => amount.ToString("N2");
/// Bu, <see cref="CultureInfo.CurrentCulture"/> kullanır: geliştiricinin tr-TR
/// makinesinde "1.234,50", en-US CI ajanında "1,234.50" üretir.
/// </summary>
public static class PriceLabel
{
    public static string Format(decimal amount, CultureInfo culture) => amount.ToString("N2", culture);
}

/// <summary>
/// Kupon kodu üretici. Rastgelelik DIŞARIDAN verilir; test sabit seed'le
/// aynı diziyi tekrar tekrar üretebilir.
///
/// KARARSIZ SÜRÜM (yapmayın):
///   private readonly Random _random = new();   // seed'siz → her çalıştırma farklı
/// Hata yalnızca belirli bir değerde çıkıyorsa (ör. "O" ile "0" karışması),
/// test 1000 çalıştırmada bir kırılır ve senaryo bir daha üretilemez.
/// </summary>
public sealed class CouponCodeGenerator(Random random)
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // O/0, I/1 bilinçli olarak yok

    public string Next(int length = 8)
    {
        var chars = new char[length];
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = Alphabet[random.Next(Alphabet.Length)];
        }

        return new string(chars);
    }
}

/// <summary>
/// Arka planda tamamlanan bir iş. Tamamlandığını GÖZLEMLENEBİLİR bir
/// <see cref="Completion"/> görevi ile bildirir; test sabit süre beklemek
/// zorunda kalmaz.
/// </summary>
public sealed class ReportExportJob(TimeProvider time, TimeSpan processingTime)
{
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool IsCompleted => _completion.Task.IsCompleted;

    /// <summary>İş bitince tamamlanan görev — testin bekleyeceği "gözlemlenebilir koşul".</summary>
    public Task Completion => _completion.Task;

    public void Start() => _ = RunAsync();

    private async Task RunAsync()
    {
        // Gerçek iş yerine bekleme; TimeProvider sayesinde test saati kendisi ilerletir.
        await Task.Delay(processingTime, time);
        _completion.TrySetResult();
    }
}
