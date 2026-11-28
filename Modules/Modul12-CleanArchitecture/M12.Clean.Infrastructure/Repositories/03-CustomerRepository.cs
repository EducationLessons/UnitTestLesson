using M12.Clean.Application.Abstractions;
using M12.Clean.Domain.Customers;
using M12.Clean.Infrastructure.Persistence;

namespace M12.Clean.Infrastructure.Repositories;

public sealed class CustomerRepository(AppDbContext db) : ICustomerRepository
{
    public async Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await db.Customers.FindAsync([id], cancellationToken);
}
