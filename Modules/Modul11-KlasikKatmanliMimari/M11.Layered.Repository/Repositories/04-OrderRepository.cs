using M11.Layered.Core.Entities;
using M11.Layered.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace M11.Layered.Repository.Repositories;

public sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(int id) =>
        db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id);

    public async Task AddAsync(Order order) => await db.Orders.AddAsync(order);

    public void Update(Order order) => db.Orders.Update(order);
}
