using M12.Clean.Application.Abstractions;
using M12.Clean.Domain.Orders;
using M12.Clean.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace M12.Clean.Infrastructure.Repositories;

public sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    // Lines owned type olduğu için otomatik yüklenir; Include gerekmez.
    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);
}
