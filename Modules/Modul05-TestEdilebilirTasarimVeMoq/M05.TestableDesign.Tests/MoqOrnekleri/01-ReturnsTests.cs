using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 01 — Returns: "bu çağrı gelirse şunu döndür"
// Her doğrulama iki şekilde yazıldı: FluentAssertions (Should) ve xUnit'in kendi Assert'i.
public class ReturnsTests
{
    [Fact]
    public void Returns_FixedValue()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(1)).Returns(new User(1, "Ali"));

        var name = new UserService(repo.Object).GetName(1);

        name.Should().Be("Ali");        // FluentAssertions
        Assert.Equal("Ali", name);      // native
    }

    [Fact]
    public void Returns_ValueComputedFromArgument()
    {
        var repo = new Mock<IUserRepository>();
        // Parametreyi lambda'ya alıp ona göre cevap üretebiliriz.
        repo.Setup(x => x.Find(It.IsAny<int>()))
            .Returns((int id) => new User(id, $"Kullanici{id}"));

        var name = new UserService(repo.Object).GetName(7);

        name.Should().Be("Kullanici7");
        Assert.Equal("Kullanici7", name);
    }

    [Fact]
    public async Task ReturnsAsync_ForTaskReturningMethods()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.FindAsync(1)).ReturnsAsync(new User(1, "Ali"));

        var name = await new UserService(repo.Object).GetNameAsync(1);

        name.Should().Be("Ali");
        Assert.Equal("Ali", name);
    }

    [Fact]
    public void NotConfiguredCall_ReturnsDefaultValue()
    {
        var repo = new Mock<IUserRepository>();   // Setup yok

        // Loose (varsayılan) modda: null / 0 / false döner, hata fırlatmaz.
        repo.Object.Find(1).Should().BeNull();
        Assert.Null(repo.Object.Find(1));

        repo.Object.Count.Should().Be(0);
        Assert.Equal(0, repo.Object.Count);

        repo.Object.EmailExists("a@b.com").Should().BeFalse();
        Assert.False(repo.Object.EmailExists("a@b.com"));
    }

    [Fact]
    public void MockOf_OneLineSetup()
    {
        // Tek satırda mock + setup. Basit senaryolar için kısa yol.
        var repo = Mock.Of<IUserRepository>(r => r.Find(1) == new User(1, "Ali"));

        var name = new UserService(repo).GetName(1);

        name.Should().Be("Ali");
        Assert.Equal("Ali", name);
    }
}
