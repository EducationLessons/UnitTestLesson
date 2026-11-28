using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 03 — Exception senaryoları: "bağımlılık hata fırlatırsa SUT ne yapar?"
//
//   .Throws<T>()          → yeni T örneği fırlat
//   .Throws(new T("..."))  → hazır exception (mesajıyla) fırlat
//   .ThrowsAsync(ex)       → Task döndüren metotlar için
//
// Doğrulama:
//   FluentAssertions : act.Should().Throw<T>()
//   native           : Assert.Throws<T>(() => ...)  /  await Assert.ThrowsAsync<T>(() => ...)
//   (native Assert.Throws TAM tipi arar; alt sınıfı kabul etmez.)
public class ExceptionTests
{
    [Fact]
    public void Throws_ByType()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(1)).Throws<TimeoutException>();
        var service = new UserService(repo.Object);

        Func<string> act = () => service.GetName(1);
        act.Should().Throw<TimeoutException>();                       // FluentAssertions

        Assert.Throws<TimeoutException>(() => service.GetName(1));    // native
    }

    [Fact]
    public void Throws_WithInstanceAndMessage()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(1)).Throws(new InvalidOperationException("Veritabanı kapalı"));
        var service = new UserService(repo.Object);

        Func<string> act = () => service.GetName(1);
        act.Should().Throw<InvalidOperationException>().WithMessage("Veritabanı kapalı");

        var ex = Assert.Throws<InvalidOperationException>(() => service.GetName(1));
        Assert.Equal("Veritabanı kapalı", ex.Message);
    }

    [Fact]
    public async Task ThrowsAsync_ForTaskReturningMethods()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.FindAsync(1)).ThrowsAsync(new TimeoutException());
        var service = new UserService(repo.Object);

        Func<Task<string>> act = () => service.GetNameAsync(1);
        await act.Should().ThrowAsync<TimeoutException>();

        await Assert.ThrowsAsync<TimeoutException>(() => service.GetNameAsync(1));
    }

    [Fact]
    public void Throws_FromVoidMethod()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(1)).Returns(new User(1, "Ali"));
        repo.Setup(x => x.Save(It.IsAny<User>())).Throws<InvalidOperationException>();
        var service = new UserService(repo.Object);

        Action act = () => service.Rename(1, "Veli");
        act.Should().Throw<InvalidOperationException>();

        Assert.Throws<InvalidOperationException>(() => service.Rename(1, "Veli"));
    }

    [Fact]
    public void Throws_OnlyForSpecificArgument()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(-1)).Throws<ArgumentException>();
        repo.Setup(x => x.Find(1)).Returns(new User(1, "Ali"));

        // Normal çağrı
        repo.Object.Find(1).Should().NotBeNull();
        Assert.NotNull(repo.Object.Find(1));

        // Hata veren çağrı
        Action act = () => repo.Object.Find(-1);
        act.Should().Throw<ArgumentException>();
        Assert.Throws<ArgumentException>(() => repo.Object.Find(-1));
    }

    [Fact]
    public void SutOwnException_WhenDependencyReturnsNull()
    {
        var repo = new Mock<IUserRepository>();   // Find → null döner
        var service = new UserService(repo.Object);

        // Bu exception'ı mock değil, SUT'un kendisi fırlatıyor.
        Func<string> act = () => service.GetName(42);
        act.Should().Throw<KeyNotFoundException>().WithMessage("*42*");

        var ex = Assert.Throws<KeyNotFoundException>(() => service.GetName(42));
        Assert.Contains("42", ex.Message);
    }
}
