using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 07 — Property'ler: SetupGet / SetupSet / SetupProperty / SetupAllProperties
public class PropertyTests
{
    [Fact]
    public void SetupGet_ReturnsFixedValue()
    {
        var repo = new Mock<IUserRepository>();
        repo.SetupGet(x => x.Count).Returns(3);

        repo.Object.Count.Should().Be(3);
        Assert.Equal(3, repo.Object.Count);
    }

    [Fact]
    public void SetupProperty_BehavesLikeRealProperty()
    {
        var repo = new Mock<IUserRepository>();
        repo.SetupProperty(x => x.Title, "Varsayılan");   // başlangıç değeriyle

        repo.Object.Title.Should().Be("Varsayılan");
        Assert.Equal("Varsayılan", repo.Object.Title);

        repo.Object.Title = "Yeni";

        repo.Object.Title.Should().Be("Yeni");            // set edilen değer hatırlanır
        Assert.Equal("Yeni", repo.Object.Title);
    }

    [Fact]
    public void SetupAllProperties_AllPropertiesRemember()
    {
        var repo = new Mock<IUserRepository>();
        repo.SetupAllProperties();

        repo.Object.Title = "Merhaba";

        repo.Object.Title.Should().Be("Merhaba");
        Assert.Equal("Merhaba", repo.Object.Title);
    }

    [Fact]
    public void SetupSet_ThrowsWhenForbiddenValueIsSet()
    {
        var repo = new Mock<IUserRepository>();
        repo.SetupSet(x => x.Title = "yasak").Throws<ArgumentException>();

        Action act = () => repo.Object.Title = "yasak";
        act.Should().Throw<ArgumentException>();

        Assert.Throws<ArgumentException>(() => repo.Object.Title = "yasak");
    }

    [Fact]
    public void VerifyGet_And_VerifySet()
    {
        var repo = new Mock<IUserRepository>();

        repo.Object.Title = "Yeni";
        _ = repo.Object.Count;

        // Verify* kendi başına doğrulamadır; ayrıca Assert gerekmez.
        repo.VerifySet(x => x.Title = "Yeni", Times.Once);   // property'ye yazıldı mı?
        repo.VerifyGet(x => x.Count, Times.Once);            // property okundu mu?
    }
}
