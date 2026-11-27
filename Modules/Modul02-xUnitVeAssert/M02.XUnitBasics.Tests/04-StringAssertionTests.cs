using M02.XUnitBasics;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 06 — "Metin assert'leri metin sözleşmesini yakalar"
///
/// Metinde en sık yapılan hata, KARŞILAŞTIRMA KURALINI belirtmemektir.
/// Kültür (culture) ve büyük/küçük harf duyarlılığı davranışın parçasıysa
/// StringComparison'ı AÇIKÇA yazın.
/// </summary>
public class StringAssertionTests
{
    [Fact]
    public void Create_StartsWithProductPrefix()
    {
        var slug = SlugGenerator.Create("Mekanik Klavye");

        Assert.StartsWith("urun/", slug);
        Assert.EndsWith("klavye", slug);
    }

    [Fact]
    public void Create_ContainsExpectedWords()
    {
        var slug = SlugGenerator.Create("Kırmızı Işıklı Gözlük");

        Assert.Contains("kirmizi", slug);
        Assert.Contains("isikli", slug);
        Assert.DoesNotContain("ı", slug);
    }

    [Fact]
    public void Create_MatchesSlugPattern()
    {
        var slug = SlugGenerator.Create("Şeffaf Çanta 42");

        // Regex ile "biçim sözleşmesini" doğruluyoruz:
        // yalnızca küçük harf, rakam ve tire.
        Assert.Matches("^urun/[a-z0-9]+(-[a-z0-9]+)*$", slug);
        Assert.DoesNotMatch("[A-ZÇĞİÖŞÜ]", slug);
    }

    [Fact]
    public void Compare_WithExplicitStringComparison()
    {
        const string actual = "Mekanik Klavye";

        // Büyük/küçük harf farkı davranışın parçası DEĞİLSE bunu açıkça söyleyin.
        Assert.Equal("mekanik klavye", actual, ignoreCase: true);

        Assert.Contains("KLAVYE", actual, StringComparison.OrdinalIgnoreCase);

        // Türkçe 'I' tuzağı: Ordinal kurallar noktasız 'ı'yı 'I' ile eşlemez
        // ("ISIK" ile "ısık" da eşit değildir); tr-TR kültürü ise eşler.
        // Not: bu örnekte 'ş' ile 'S' de eşleşmez.
        // Bu yüzden teknik metinlerde (slug, kod, id) Ordinal tercih edilir.
        Assert.False(string.Equals("ISIK", "ışık", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Create_WithBlankInput_Throws()
    {
        Assert.Throws<ArgumentException>(() => SlugGenerator.Create("   "));
    }
}
