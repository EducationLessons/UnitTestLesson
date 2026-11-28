using M11.Layered.Core.Entities;

namespace M11.Layered.Core.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int id);
}
