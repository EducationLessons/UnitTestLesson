using M11.Layered.Core.Entities;
using M11.Layered.Core.Repositories;

namespace M11.Layered.Repository.Repositories;

public sealed class CustomerRepository(AppDbContext db) : ICustomerRepository
{
    public async Task<Customer?> GetByIdAsync(int id) => await db.Customers.FindAsync(id);
}
