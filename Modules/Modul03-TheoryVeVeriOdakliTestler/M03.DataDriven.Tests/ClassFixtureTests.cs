using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 06 — "IClassFixture pahalı sınıf bağlamını paylaşır"
///
/// Normalde xUnit HER TEST için sınıfın yeni bir örneğini yaratır.
/// Ama kurulum pahalıysa (50 ms bile olsa 100 testte 5 saniye eder),
/// IClassFixture&lt;T&gt; ile SINIF BAŞINA TEK BİR bağlam oluşturursunuz.
///
/// Fixture:
///   • sınıftaki ilk testten önce bir kez oluşturulur,
///   • son testten sonra Dispose edilir,
///   • constructor üzerinden enjekte edilir.
///
/// ALTIN KURAL: paylaşılan bağlam DEĞİŞTİRİLEBİLİR (mutable) durum içeriyorsa
/// testler birbirini etkiler. Ya salt-okunur tutun ya da her testte sıfırlayın.
/// </summary>
public class ClassFixtureTests : IClassFixture<ReferenceDataStore>
{
    private readonly ReferenceDataStore _referenceData;

    public ClassFixtureTests(ReferenceDataStore referenceData)
    {
        // Fixture constructor ile enjekte edilir.
        _referenceData = referenceData;
    }

    [Fact]
    public void CityFor_KnownPlateCode_ReturnsCityName()
    {
        Assert.Equal("İstanbul", _referenceData.CityFor("34"));
    }

    [Fact]
    public void CityFor_UnknownPlateCode_ReturnsNull()
    {
        Assert.Null(_referenceData.CityFor("99"));
    }

    [Fact]
    public void Fixture_IsNotDisposedWhileTestsRun()
    {
        // Fixture yaşam döngüsü test sınıfının tamamını kapsar.
        Assert.False(_referenceData.IsDisposed);
    }
}
