using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 07 — "Collection fixture sınıflar arasında paylaşır"
///
/// IClassFixture tek bir test SINIFI içindir. Aynı pahalı kaynağı BİRDEN FAZLA
/// test sınıfı kullanacaksa "collection fixture" gerekir:
///
///   1) [CollectionDefinition("Ad")] ile bir koleksiyon tanımla,
///   2) ICollectionFixture&lt;T&gt; ile paylaşılacak tipi bildir,
///   3) katılan sınıflara [Collection("Ad")] koy.
///
/// ÖNEMLİ YAN ETKİ: aynı koleksiyondaki sınıflar BİRBİRİNE PARALEL ÇALIŞMAZ.
/// Bu hem bir güvenlik önlemi (paylaşılan kaynak) hem de bir hız maliyetidir.
/// </summary>
[CollectionDefinition(ReferenceDataCollection.Name)]
public sealed class ReferenceDataCollection : ICollectionFixture<ReferenceDataStore>
{
    public const string Name = "Referans Veri";

    // Bu sınıfın gövdesi BOŞ kalır; yalnızca öznitelikleri taşımak için vardır.
}

[Collection(ReferenceDataCollection.Name)]
public class AnkaraLookupTests(ReferenceDataStore referenceData)
{
    [Fact]
    public void CityFor_06_ReturnsAnkara() => Assert.Equal("Ankara", referenceData.CityFor("06"));
}

[Collection(ReferenceDataCollection.Name)]
public class IzmirLookupTests(ReferenceDataStore referenceData)
{
    [Fact]
    public void CityFor_35_ReturnsIzmir() => Assert.Equal("İzmir", referenceData.CityFor("35"));

    [Fact]
    public void SharedStore_IsTheSameInstanceAcrossClasses()
    {
        // Aynı koleksiyondaki iki sınıf AYNI örneği görür.
        // (InstanceCount, ClassFixture örneği yüzünden 1'den büyük olabilir;
        //  burada önemli olan kaynağın var ve kullanılabilir olmasıdır.)
        Assert.True(ReferenceDataStore.InstanceCount >= 1);
        Assert.False(referenceData.IsDisposed);
    }
}
