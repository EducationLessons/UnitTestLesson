using M12.Clean.Domain.Customers;

namespace M12.Clean.Application.Abstractions;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
