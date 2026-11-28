namespace M05.TestableDesign.Tests.MoqOrnekleri;

// Bu klasördeki tüm örnekler aynı küçük tipleri kullanır.
// Amaç Moq'un METOTLARINI öğrenmek; iş mantığı bilerek çok basit.

public record User(int Id, string Name);

public interface IUserRepository
{
    User? Find(int id);                         // değer döner
    Task<User?> FindAsync(int id);              // async değer döner
    void Save(User user);                       // void metot
    bool EmailExists(string email);             // string parametre (regex örneği için)
    bool TryGetName(int id, out string name);   // out parametre

    int Count { get; }                          // salt okunur property
    string Title { get; set; }                  // okunur/yazılır property

    event EventHandler Changed;                 // event
}

/// <summary>Test edilen (SUT) küçük sınıf.</summary>
public class UserService(IUserRepository repo)
{
    public string GetName(int id)
    {
        var user = repo.Find(id);
        return user?.Name ?? throw new KeyNotFoundException($"Kullanıcı yok: {id}");
    }

    public async Task<string> GetNameAsync(int id)
    {
        var user = await repo.FindAsync(id);
        return user?.Name ?? throw new KeyNotFoundException($"Kullanıcı yok: {id}");
    }

    public void Rename(int id, string newName)
    {
        var user = repo.Find(id) ?? throw new KeyNotFoundException($"Kullanıcı yok: {id}");
        repo.Save(user with { Name = newName });
    }
}

/// <summary>Interface değil, SINIF: CallBase örneği için virtual metotlar.</summary>
public class Greeter
{
    public virtual string Name() => "Gerçek";

    public virtual string Hello() => $"Merhaba {Name()}";
}
