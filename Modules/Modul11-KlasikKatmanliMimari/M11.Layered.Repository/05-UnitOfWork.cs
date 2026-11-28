using M11.Layered.Core.Repositories;

namespace M11.Layered.Repository;

public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public Task CommitAsync() => db.SaveChangesAsync();
}
