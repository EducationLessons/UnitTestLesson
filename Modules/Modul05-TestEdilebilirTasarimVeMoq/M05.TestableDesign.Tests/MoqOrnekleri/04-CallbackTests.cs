using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 04 — Callback: "çağrı gelince ayrıca şu kodu da çalıştır"
// En sık kullanım: SUT'un mock'a ne gönderdiğini YAKALAMAK.
public class CallbackTests
{
    [Fact]
    public void Callback_CapturesArgument()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(1)).Returns(new User(1, "Ali"));

        User? saved = null;
        repo.Setup(x => x.Save(It.IsAny<User>()))
            .Callback<User>(u => saved = u);          // argümanı yakala

        new UserService(repo.Object).Rename(1, "Veli");

        saved.Should().NotBeNull();
        Assert.NotNull(saved);

        saved!.Name.Should().Be("Veli");
        Assert.Equal("Veli", saved.Name);
    }

    [Fact]
    public void Callback_CountsCalls()
    {
        var repo = new Mock<IUserRepository>();
        var calls = 0;
        repo.Setup(x => x.Find(It.IsAny<int>())).Callback(() => calls++);

        repo.Object.Find(1);
        repo.Object.Find(2);

        calls.Should().Be(2);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Callback_ThenReturns()
    {
        var repo = new Mock<IUserRepository>();
        var log = new List<int>();
        repo.Setup(x => x.Find(It.IsAny<int>()))
            .Callback<int>(id => log.Add(id))                  // önce kaydet
            .Returns((int id) => new User(id, "Ali"));         // sonra değer dön

        var user = repo.Object.Find(5);

        log.Should().Equal(5);
        Assert.Equal([5], log);

        user!.Id.Should().Be(5);
        Assert.Equal(5, user.Id);
    }
}
