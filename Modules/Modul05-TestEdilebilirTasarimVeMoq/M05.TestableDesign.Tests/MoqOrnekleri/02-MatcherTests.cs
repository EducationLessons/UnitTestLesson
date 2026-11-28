using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 02 — Argüman eşleştiriciler (It.*): "hangi argümanlarla çağrılırsa"
public class MatcherTests
{
    [Fact]
    public void ExactValue_MatchesOnlyThatValue()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(1)).Returns(new User(1, "Ali"));

        repo.Object.Find(1).Should().NotBeNull();
        Assert.NotNull(repo.Object.Find(1));

        repo.Object.Find(2).Should().BeNull();       // eşleşmedi → default
        Assert.Null(repo.Object.Find(2));
    }

    [Fact]
    public void IsAny_MatchesAnyValue()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(It.IsAny<int>())).Returns(new User(0, "Herkes"));

        repo.Object.Find(1).Should().NotBeNull();
        Assert.NotNull(repo.Object.Find(1));

        repo.Object.Find(999).Should().NotBeNull();
        Assert.NotNull(repo.Object.Find(999));
    }

    [Fact]
    public void Is_MatchesByCondition()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(It.Is<int>(id => id > 100))).Returns(new User(101, "VIP"));

        repo.Object.Find(500).Should().NotBeNull();
        Assert.NotNull(repo.Object.Find(500));

        repo.Object.Find(5).Should().BeNull();
        Assert.Null(repo.Object.Find(5));
    }

    [Fact]
    public void IsIn_MatchesValuesInList()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(It.IsIn(1, 2, 3))).Returns(new User(1, "Takım"));

        repo.Object.Find(2).Should().NotBeNull();
        Assert.NotNull(repo.Object.Find(2));

        repo.Object.Find(4).Should().BeNull();
        Assert.Null(repo.Object.Find(4));
    }

    [Fact]
    public void IsInRange_MatchesValuesInRange()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(It.IsInRange(10, 20, Moq.Range.Inclusive))).Returns(new User(10, "Aralık"));

        repo.Object.Find(15).Should().NotBeNull();
        Assert.NotNull(repo.Object.Find(15));

        repo.Object.Find(21).Should().BeNull();
        Assert.Null(repo.Object.Find(21));
    }

    [Fact]
    public void IsRegex_MatchesStringsByPattern()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.EmailExists(It.IsRegex(@".*@gmail\.com"))).Returns(true);

        repo.Object.EmailExists("ali@gmail.com").Should().BeTrue();
        Assert.True(repo.Object.EmailExists("ali@gmail.com"));

        repo.Object.EmailExists("ali@firma.com").Should().BeFalse();
        Assert.False(repo.Object.EmailExists("ali@firma.com"));
    }

    [Fact]
    public void IsNotNull_MatchesAnyNonNullObject()
    {
        var repo = new Mock<IUserRepository>();
        var saved = 0;
        repo.Setup(x => x.Save(It.IsNotNull<User>())).Callback(() => saved++);

        repo.Object.Save(new User(1, "Ali"));

        saved.Should().Be(1);
        Assert.Equal(1, saved);
    }
}
