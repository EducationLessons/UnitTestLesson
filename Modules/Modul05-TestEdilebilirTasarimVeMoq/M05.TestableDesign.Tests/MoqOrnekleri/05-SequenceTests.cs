using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 05 — SetupSequence: "1. çağrıda şunu, 2. çağrıda bunu döndür"
// Retry / "ilk deneme patlar, ikincisi geçer" senaryoları için. İdareli kullanın.
// DİKKAT: Her çağrı sıradaki adımı tüketir; bu yüzden aşağıda her doğrulama
// (FluentAssertions ve native) kendi adımına bakıyor.
public class SequenceTests
{
    [Fact]
    public void SetupSequence_DifferentValuePerCall()
    {
        var repo = new Mock<IUserRepository>();
        repo.SetupSequence(x => x.Find(1))
            .Returns(new User(1, "Ali"))      // 1. çağrı
            .Returns(new User(1, "Veli"))     // 2. çağrı
            .Returns((User?)null);            // 3. çağrı

        repo.Object.Find(1)!.Name.Should().Be("Ali");        // FluentAssertions
        Assert.Equal("Veli", repo.Object.Find(1)!.Name);     // native
        Assert.Null(repo.Object.Find(1));
    }

    [Fact]
    public void SetupSequence_FailsFirstThenSucceeds()
    {
        var repo = new Mock<IUserRepository>();
        repo.SetupSequence(x => x.Find(1))
            .Throws<TimeoutException>()                // 1. çağrı patlar (FluentAssertions)
            .Throws<TimeoutException>()                // 2. çağrı patlar (native)
            .Returns(new User(1, "Ali"));              // 3. çağrı başarılı

        var service = new UserService(repo.Object);

        Func<string> firstCall = () => service.GetName(1);
        firstCall.Should().Throw<TimeoutException>();

        Assert.Throws<TimeoutException>(() => service.GetName(1));

        var name = service.GetName(1);
        name.Should().Be("Ali");
        Assert.Equal("Ali", name);
    }

    [Fact]
    public async Task SetupSequence_Async()
    {
        var repo = new Mock<IUserRepository>();
        repo.SetupSequence(x => x.FindAsync(1))
            .ReturnsAsync(new User(1, "Ali"))
            .ThrowsAsync(new TimeoutException())       // FluentAssertions
            .ThrowsAsync(new TimeoutException());      // native

        var user = await repo.Object.FindAsync(1);
        user!.Name.Should().Be("Ali");
        Assert.Equal("Ali", user.Name);

        Func<Task> second = () => repo.Object.FindAsync(1);
        await second.Should().ThrowAsync<TimeoutException>();

        await Assert.ThrowsAsync<TimeoutException>(() => repo.Object.FindAsync(1));
    }
}
