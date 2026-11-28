using M11.Layered.Core.Entities;

namespace M11.Layered.Core.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id);
    Task AddAsync(Order order);
    void Update(Order order);
}
