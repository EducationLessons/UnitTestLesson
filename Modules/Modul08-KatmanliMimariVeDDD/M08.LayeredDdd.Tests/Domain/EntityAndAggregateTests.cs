using FluentAssertions;
using M08.LayeredDdd.Domain.Entities;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Tests.Domain;

/// <summary>
/// KONU 03, 07, 08 — "Alan testleri iş kararlarını korur",
///                   "Varlık ve aggregate farklı test edilir",
///                   "Değişmezler her işlemden SONRA da geçerli olmalıdır"
///
/// VARLIK testinin odağı  : KİMLİK ve DURUM GEÇİŞLERİ.
/// AGGREGATE testinin odağı: TUTARLILIK SINIRI içindeki DEĞİŞMEZLER.
///
/// Dikkat edin: bu testlerde hiçbir framework, veritabanı veya mock YOK.
/// Alan modeli iyi izole edilmişse alan testleri saf C# ile yazılır.
/// </summary>
public class EntityAndAggregateTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private static Order DraftWithOneLine()
    {
        var order = new Order(OrderId.New(), CustomerId.New());
        order.AddLine("KLAVYE-01", 2, Money.Try(750m));
        return order;
    }

    // --- VARLIK: KİMLİK -----------------------------------------------------
    [Fact]
    public void TwoOrdersWithSameId_AreTheSameEntity_EvenWithDifferentContent()
    {
        var id = OrderId.New();
        var customerId = CustomerId.New();

        var first = new Order(id, customerId);
        var second = new Order(id, customerId);
        second.AddLine("MOUSE-01", 1, Money.Try(250m));

        // İçerikleri FARKLI, kimlikleri AYNI → aynı varlık.
        first.Should().Be(second);
    }

    [Fact]
    public void TwoOrdersWithDifferentIds_AreDifferentEntities()
    {
        var customerId = CustomerId.New();

        new Order(OrderId.New(), customerId)
            .Should().NotBe(new Order(OrderId.New(), customerId));
    }

    // --- VARLIK: DURUM GEÇİŞLERİ -------------------------------------------
    [Fact]
    public void NewOrder_StartsAsDraft()
    {
        new Order(OrderId.New(), CustomerId.New()).Status.Should().Be(OrderStatus.Draft);
    }

    [Fact]
    public void Place_MovesOrderFromDraftToPlaced()
    {
        var order = DraftWithOneLine();

        order.Place(Now);

        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public void Cancel_MovesOrderFromPlacedToCancelled()
    {
        var order = DraftWithOneLine();
        order.Place(Now);

        order.Cancel("Müşteri vazgeçti", Now.AddHours(1));

        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_OnDraftOrder_IsRejected()
    {
        // GEÇERSİZ GEÇİŞ: taslak sipariş iptal edilemez.
        var order = DraftWithOneLine();

        var act = () => order.Cancel("Neden", Now);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Yalnızca verilmiş sipariş*");
    }

    [Fact]
    public void Cancel_Twice_IsRejected()
    {
        var order = DraftWithOneLine();
        order.Place(Now);
        order.Cancel("İlk iptal", Now);

        var act = () => order.Cancel("İkinci iptal", Now);

        act.Should().Throw<InvalidOperationException>();
    }

    // --- AGGREGATE: DEĞİŞMEZLER --------------------------------------------
    [Fact]
    public void Place_WithNoLines_IsRejected()
    {
        // DEĞİŞMEZ #1: boş sipariş verilemez.
        var order = new Order(OrderId.New(), CustomerId.New());

        var act = () => order.Place(Now);

        act.Should().Throw<InvalidOperationException>().WithMessage("Boş sipariş verilemez.");
        order.Status.Should().Be(OrderStatus.Draft, "başarısız işlem durumu DEĞİŞTİRMEMELİ");
    }

    [Fact]
    public void AddLine_AfterPlace_IsRejected()
    {
        // DEĞİŞMEZ #2: verilmiş siparişe satır eklenemez.
        var order = DraftWithOneLine();
        order.Place(Now);

        var act = () => order.AddLine("MOUSE-01", 1, Money.Try(250m));

        act.Should().Throw<InvalidOperationException>();
        order.Lines.Should().HaveCount(1, "reddedilen işlem aggregate'i kirletmemeli");
    }

    [Fact]
    public void AddLine_ExceedingMaxTotal_IsRejected_AndAggregateStaysConsistent()
    {
        // DEĞİŞMEZ #3: limit aşılamaz.
        // KRİTİK: işlem reddedildikten SONRA da aggregate tutarlı kalmalı.
        var order = new Order(OrderId.New(), CustomerId.New());
        order.AddLine("SUNUCU-01", 1, Money.Try(499_000m));

        var act = () => order.AddLine("SUNUCU-02", 1, Money.Try(2_000m));

        act.Should().Throw<InvalidOperationException>().WithMessage("*limitini aşamaz*");
        order.Total.Amount.Should().Be(499_000m);
        order.Lines.Should().HaveCount(1);
    }

    [Fact]
    public void AddLine_ExactlyAtMaxTotal_IsAccepted()
    {
        // SINIR: limitin TAM ÜSTÜ kabul edilir.
        var order = new Order(OrderId.New(), CustomerId.New());

        var act = () => order.AddLine("SUNUCU-01", 1, Order.MaxTotal);

        act.Should().NotThrow();
        order.Total.Should().Be(Order.MaxTotal);
    }

    [Fact]
    public void Total_IsSumOfLineTotals()
    {
        var order = new Order(OrderId.New(), CustomerId.New());
        order.AddLine("KLAVYE-01", 2, Money.Try(750m));  // 1500
        order.AddLine("MOUSE-01", 3, Money.Try(250m));   //  750

        order.Total.Should().Be(Money.Try(2_250m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddLine_WithNonPositiveQuantity_IsRejected(int quantity)
    {
        var order = new Order(OrderId.New(), CustomerId.New());

        var act = () => order.AddLine("KLAVYE-01", quantity, Money.Try(750m));

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
