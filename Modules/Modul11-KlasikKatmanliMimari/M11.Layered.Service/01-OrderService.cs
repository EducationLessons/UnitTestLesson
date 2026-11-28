using M11.Layered.Core.Dtos;
using M11.Layered.Core.Entities;
using M11.Layered.Core.Exceptions;
using M11.Layered.Core.Repositories;
using M11.Layered.Core.Services;
using Microsoft.Extensions.Logging;

namespace M11.Layered.Service;

/// <summary>
/// KLASİK KATMANLI MİMARİ — "Şişman servis" (fat service / transaction script).
///
/// İŞ KURALLARININ TAMAMI BURADA:
///   K1. Sipariş en az bir satır içerir; her satırın adedi 1–10 arasındadır.
///   K2. Stok yetmiyorsa sipariş reddedilir; sipariş verilince stok düşer.
///   K3. VIP müşteri ara toplam üzerinden %10 indirim alır.
///   K4. İndirim sonrası tutar 500 TL ve üzerindeyse kargo bedava, değilse 50 TL.
///   K5. Sipariş yalnızca Pending iken ve verildikten sonraki 24 saat içinde iptal edilebilir;
///       iptalde stok geri eklenir.
///
/// UNIT TEST ZORLUĞU (derste gösterilecek):
///   • 6 bağımlılık var. "VIP %10 indirim" gibi BASİT bir kuralı test etmek için bile
///     müşteri, ürün, sipariş repository'leri, unit of work, bildirim ve logger hazırlanmalı.
///   • Kurallar veri erişimi, bildirim ve loglama ile iç içe; tek bir kuralı izole edemezsiniz.
///   • K5 doğrudan DateTime.UtcNow kullanıyor: saati kontrol edemezsiniz. "Tam 24. saat"
///     sınırını deterministik test etmenin yolu yok.
///   • Varlıklar anemik: test, servisin stok/toplam alanlarını doğru SET ettiğini kontrol eder;
///     yani testler davranışı değil, servisin iç adımlarını izler.
/// </summary>
public sealed class OrderService(
    IProductRepository productRepository,
    ICustomerRepository customerRepository,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    INotificationService notificationService,
    ILogger<OrderService> logger) : IOrderService
{
    private const int MaxQuantityPerLine = 10;
    private const decimal VipDiscountRate = 0.10m;
    private const decimal FreeShippingThreshold = 500m;
    private const decimal StandardShippingFee = 50m;
    private static readonly TimeSpan CancellationWindow = TimeSpan.FromHours(24);

    public async Task<OrderDto> PlaceOrderAsync(PlaceOrderRequest request)
    {
        // K1 — biçimsel kontroller
        if (request.Lines is null || request.Lines.Count == 0)
            throw new BusinessException("Sipariş en az bir satır içermelidir.");

        foreach (var line in request.Lines)
        {
            if (line.Quantity < 1 || line.Quantity > MaxQuantityPerLine)
                throw new BusinessException($"Adet 1 ile {MaxQuantityPerLine} arasında olmalıdır.");
        }

        var customer = await customerRepository.GetByIdAsync(request.CustomerId)
                       ?? throw new NotFoundException($"Müşteri bulunamadı: {request.CustomerId}");

        var order = new Order
        {
            CustomerId = customer.Id,
            CreatedAtUtc = DateTime.UtcNow, // gizli bağımlılık: sistem saati
            Status = OrderStatus.Pending,
        };

        foreach (var line in request.Lines)
        {
            var product = await productRepository.GetByIdAsync(line.ProductId)
                          ?? throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");

            // K2 — stok kontrolü ve düşümü (ürün kendini korumuyor, servis koruyor)
            if (product.Stock < line.Quantity)
                throw new BusinessException($"'{product.Name}' için yeterli stok yok.");

            product.Stock -= line.Quantity;
            productRepository.Update(product);

            order.Lines.Add(new OrderLine
            {
                ProductId = product.Id,
                Quantity = line.Quantity,
                UnitPrice = product.Price,
            });
        }

        // K3 + K4 — fiyatlandırma
        order.Subtotal = order.Lines.Sum(l => l.UnitPrice * l.Quantity);
        order.Discount = customer.IsVip ? Math.Round(order.Subtotal * VipDiscountRate, 2) : 0m;
        var afterDiscount = order.Subtotal - order.Discount;
        order.ShippingFee = afterDiscount >= FreeShippingThreshold ? 0m : StandardShippingFee;
        order.Total = afterDiscount + order.ShippingFee;

        await orderRepository.AddAsync(order);
        await unitOfWork.CommitAsync();

        logger.LogInformation("Sipariş oluşturuldu: {OrderId}, tutar {Total}", order.Id, order.Total);
        await notificationService.SendAsync(customer.Email, $"Siparişiniz alındı. Tutar: {order.Total:N2} TL");

        return ToDto(order);
    }

    public async Task CancelOrderAsync(int orderId)
    {
        var order = await orderRepository.GetByIdAsync(orderId)
                    ?? throw new NotFoundException($"Sipariş bulunamadı: {orderId}");

        // K5 — durum ve süre kontrolü
        if (order.Status != OrderStatus.Pending)
            throw new BusinessException("Yalnızca bekleyen siparişler iptal edilebilir.");

        if (DateTime.UtcNow - order.CreatedAtUtc > CancellationWindow) // yine sistem saati
            throw new BusinessException("Sipariş 24 saati geçtiği için iptal edilemez.");

        foreach (var line in order.Lines)
        {
            var product = await productRepository.GetByIdAsync(line.ProductId)
                          ?? throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");

            product.Stock += line.Quantity;
            productRepository.Update(product);
        }

        order.Status = OrderStatus.Cancelled;
        orderRepository.Update(order);
        await unitOfWork.CommitAsync();

        var customer = await customerRepository.GetByIdAsync(order.CustomerId);
        if (customer is not null)
            await notificationService.SendAsync(customer.Email, $"{order.Id} numaralı siparişiniz iptal edildi.");

        logger.LogInformation("Sipariş iptal edildi: {OrderId}", order.Id);
    }

    public async Task<OrderDto> GetByIdAsync(int orderId)
    {
        var order = await orderRepository.GetByIdAsync(orderId)
                    ?? throw new NotFoundException($"Sipariş bulunamadı: {orderId}");
        return ToDto(order);
    }

    private static OrderDto ToDto(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status,
        order.Subtotal,
        order.Discount,
        order.ShippingFee,
        order.Total,
        order.Lines.Select(l => new OrderLineDto(l.ProductId, l.Quantity, l.UnitPrice)).ToList());
}
