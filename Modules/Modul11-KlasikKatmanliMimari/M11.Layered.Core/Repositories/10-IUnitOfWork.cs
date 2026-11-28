namespace M11.Layered.Core.Repositories;

/// <summary>Tüm değişiklikleri tek seferde kalıcı hâle getirir (SaveChanges).</summary>
public interface IUnitOfWork
{
    Task CommitAsync();
}
