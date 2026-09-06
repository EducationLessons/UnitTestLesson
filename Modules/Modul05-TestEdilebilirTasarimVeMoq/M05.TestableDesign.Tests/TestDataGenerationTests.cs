using AutoFixture;
using Bogus;
using FluentAssertions;
using M05.TestableDesign.Domain;
using M05.TestableDesign.Tests.Builders;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 04–05 — "Test verisini bilinçli kur" + "AutoFixture ve Bogus"
///
///   BUILDER / OBJECT MOTHER : niyet belli, okunabilir, elle kontrol.
///   AutoFixture             : nesne grafiğini otomatik doldurur (gürültüyü azaltır).
///   Bogus                   : GERÇEKÇİ sahte veri (isim, e-posta, adres...).
///
/// ALTIN KURAL: üretilen değerler SENARYOYU GİZLEMEMELİ.
/// Senaryo için önemli olan alanı MUTLAKA elle (Freeze/With) belirleyin.
/// Ayrıca tekrarlanabilirlik gerekiyorsa TOHUMU (seed) sabitleyin.
/// </summary>
public class TestDataGenerationTests
{
    [Fact]
    public void Builder_MakesTheImportantFieldObvious()
    {
        // Okuyan kişi anında görüyor: bu testte önemli olan tek şey ORAN.
        var coupon = new CouponBuilder().WithRate(0.25m).Build();

        coupon.DiscountRate.Should().Be(0.25m);
        coupon.Code.Should().Be("BAHAR10", "diğer alanlar güvenli varsayılanlardır");
    }

    [Fact]
    public void ObjectMother_NamesTheScenario()
    {
        // "TenPercentExpired" ismi, senaryoyu tek kelimede anlatıyor.
        var coupon = Coupons.TenPercentExpired();

        coupon.IsValidAt(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))
            .Should().BeFalse();
    }

    [Fact]
    public void AutoFixture_FillsIrrelevantFields()
    {
        var fixture = new Fixture();

        // Senaryo için önemli olan alanı KESİNLEŞTİRİYORUZ...
        var coupon = fixture.Build<Coupon>()
            .With(c => c.DiscountRate, 0.15m)
            .With(c => c.ExpiresAt, new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero))
            // ...Code ise umurumuzda değil, AutoFixture doldursun.
            .Create();

        coupon.DiscountRate.Should().Be(0.15m);
        coupon.Code.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void AutoFixture_Freeze_KeepsTheSameInstanceAcrossTheGraph()
    {
        var fixture = new Fixture();

        // Freeze: aynı tipten üretilen HER nesne artık bu örnek olur.
        // Tekrarlanabilirlik gerektiğinde kritik.
        var frozenCurrency = fixture.Freeze<string>();

        var first = fixture.Create<string>();
        var second = fixture.Create<string>();

        first.Should().Be(frozenCurrency);
        second.Should().Be(frozenCurrency);
    }

    [Fact]
    public void Bogus_ProducesRealisticButRepeatableData()
    {
        // TOHUM SABİT: aynı testi 1000 kez çalıştırsanız aynı veriyi üretir.
        // Tohum vermezseniz test bugün geçer, yarın kırılır ve tekrar üretemezsiniz.
        var faker = new Faker<CustomerProfile>("tr")
            .UseSeed(20260314)
            .RuleFor(c => c.FullName, f => f.Name.FullName())
            .RuleFor(c => c.Email, (f, c) => f.Internet.Email(c.FullName))
            .RuleFor(c => c.City, f => f.Address.City());

        var first = faker.Generate();

        var sameFaker = new Faker<CustomerProfile>("tr")
            .UseSeed(20260314)
            .RuleFor(c => c.FullName, f => f.Name.FullName())
            .RuleFor(c => c.Email, (f, c) => f.Internet.Email(c.FullName))
            .RuleFor(c => c.City, f => f.Address.City());

        var second = sameFaker.Generate();

        first.FullName.Should().Be(second.FullName);
        first.Email.Should().Contain("@");
        first.City.Should().NotBeNullOrWhiteSpace();
    }
}

/// <summary>Bogus örneği için basit bir müşteri profili.</summary>
public sealed class CustomerProfile
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
}
