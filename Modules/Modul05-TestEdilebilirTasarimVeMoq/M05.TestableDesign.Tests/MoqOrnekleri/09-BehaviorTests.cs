using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 09 — Mock davranışı: Loose / Strict / CallBase / Mock.Get
public class BehaviorTests
{
    [Fact]
    public void Strict_ThrowsForCallsWithoutSetup()
    {
        var repo = new Mock<IUserRepository>(MockBehavior.Strict);

        Action act = () => repo.Object.Find(1);   // Setup yok → hata
        act.Should().Throw<MockException>();

        Assert.Throws<MockException>(() => repo.Object.Find(1));
    }

    [Fact]
    public void Strict_WorksWhenSetupExists()
    {
        var repo = new Mock<IUserRepository>(MockBehavior.Strict);
        repo.Setup(x => x.Find(1)).Returns(new User(1, "Ali"));

        repo.Object.Find(1).Should().NotBeNull();
        Assert.NotNull(repo.Object.Find(1));
    }

    [Fact]
    public void CallBase_RealMethodsRunUnlessSetUp()
    {
        // Sınıf mock'u: virtual metotlar taklit edilir, gerisi GERÇEK kod çalışır.
        var greeter = new Mock<Greeter> { CallBase = true };
        greeter.Setup(x => x.Name()).Returns("Sahte");

        // Hello() gerçek kod; içindeki Name() ise sahte.
        greeter.Object.Hello().Should().Be("Merhaba Sahte");
        Assert.Equal("Merhaba Sahte", greeter.Object.Hello());
    }

    [Fact]
    public void MockGet_FindsMockFromObject()
    {
        var repo = new Mock<IUserRepository>();
        IUserRepository fake = repo.Object;      // elimizde sadece .Object var

        var sameMock = Mock.Get(fake);           // .Object'ten mock'a geri dön
        sameMock.Setup(x => x.Count).Returns(5);

        fake.Count.Should().Be(5);
        Assert.Equal(5, fake.Count);
    }
}
