using FluentAssertions;
using M08.LayeredDdd.Domain.Entities;
using M08.LayeredDdd.Domain.Events;
using M08.LayeredDdd.Domain.Services;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Tests.Domain;

/// <summary>
/// KONU 09 — "Alan olayları ve alan servisleri davranışsal test ister"
///
/// OLAY testinin üç sorusu:
///   1. Olay ANLAMLI VERİYLE yayınlandı mı?
///   2. ERKEN yayınlanmadı mı? (işlem başarısızken olay OLMAMALI)
///   3. MÜKERRER yayınlanmadı mı?
///
/// ALAN SERVİSİ testinin sorusu:
///   Bir İŞ SONUCU üretiyor mu? (altyapı işi yapmıyor, değil mi?)
/// </summary>
public class DomainEventTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private static Order OrderWorth1500()
    {
        var order = new Order(OrderId.New(), CustomerId.New());
        order.AddLine("KLAVYE-01", 2, Money.Try(750m));
        return order;
    }

    [Fact]
    public void Place_RaisesOrderPlacedWithMeaningfulData()
    {
        var order = OrderWorth1500();

        order.Place(Now);

        var @event = order.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<OrderPlaced>().Subject;

        @event.OrderId.Should().Be(order.Id);
        @event.CustomerId.Should().Be(order.CustomerId);
        @event.Total.Should().Be(Money.Try(1_500m));
        // Zaman DIŞARIDAN verildiği için deterministik olarak doğrulanabiliyor.
        @event.OccurredAt.Should().Be(Now);
    }

    [Fact]
    public void AddLine_DoesNotRaiseAnyEvent()
    {
        // ERKEN OLAY YOK: sipariş henüz "gerçekleşmiş" bir iş olayı değil.
        var order = OrderWorth1500();

        order.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void FailedPlace_DoesNotRaiseAnyEvent()
    {
        // Başarısız işlem olay üretmemeli — aksi halde aşağı akış sistemleri
        // gerçekleşmemiş bir olaya tepki verir.
        var order = new Order(OrderId.New(), CustomerId.New());

        var act = () => order.Place(Now);

        act.Should().Throw<InvalidOperationException>();
        order.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Place_RaisesExactlyOneEvent_EvenAfterCancel()
    {
        // MÜKERRER OLAY YOK, ama iptal AYRI bir olay üretir.
        var order = OrderWorth1500();
        order.Place(Now);
        order.Cancel("Vazgeçildi", Now.AddMinutes(5));

        order.DomainEvents.Should().HaveCount(2);
        order.DomainEvents.OfType<OrderPlaced>().Should().ContainSingle();
        order.DomainEvents.OfType<OrderCancelled>().Should().ContainSingle();
    }

    [Fact]
    public void DequeueEvents_ClearsTheQueue()
    {
        // Olaylar yayınlandıktan sonra tekrar yayınlanmamalı.
        var order = OrderWorth1500();
        order.Place(Now);

        order.DequeueEvents().Should().HaveCount(1);
        order.DomainEvents.Should().BeEmpty();
        order.DequeueEvents().Should().BeEmpty();
    }

    // --- ALAN SERVİSİ -------------------------------------------------------
    [Fact]
    public void CalculateDiscount_AboveThreshold_IncludesFreeShipping()
    {
        var order = new Order(OrderId.New(), CustomerId.New());
        order.AddLine("MONITOR-27", 1, Money.Try(2_500m));

        var discount = ShippingDiscountService.CalculateDiscount(
            order, isLoyalCustomer: false, shippingCost: Money.Try(60m));

        discount.Should().Be(Money.Try(60m));
    }

    [Fact]
    public void CalculateDiscount_BelowThreshold_ForRegularCustomer_IsZero()
    {
        var discount = ShippingDiscountService.CalculateDiscount(
            OrderWorth1500(), isLoyalCustomer: false, shippingCost: Money.Try(60m));

        discount.Should().Be(Money.Try(0m));
    }

    [Fact]
    public void CalculateDiscount_ForLoyalCustomer_AddsFivePercent()
    {
        // 1500 TL'nin %5'i = 75 TL. Kargo indirimi yok (eşik altı).
        var discount = ShippingDiscountService.CalculateDiscount(
            OrderWorth1500(), isLoyalCustomer: true, shippingCost: Money.Try(60m));

        discount.Should().Be(Money.Try(75m));
    }

    [Fact]
    public void CalculateDiscount_AtExactThreshold_IsIncluded()
    {
        // SINIR: 2000 TL DAHİL.
        var order = new Order(OrderId.New(), CustomerId.New());
        order.AddLine("PAKET", 1, ShippingDiscountService.FreeShippingThreshold);

        var discount = ShippingDiscountService.CalculateDiscount(
            order, isLoyalCustomer: false, shippingCost: Money.Try(60m));

        discount.Should().Be(Money.Try(60m));
    }
}
