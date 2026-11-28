using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 08 — out parametre ve event
public class OutParamAndEventTests
{
    [Fact]
    public void Setup_OutParameter()
    {
        var repo = new Mock<IUserRepository>();

        // out değerini önce bir değişkene koyuyoruz, Setup'ta o değişkeni veriyoruz.
        var name = "Ali";
        repo.Setup(x => x.TryGetName(1, out name)).Returns(true);

        var found = repo.Object.TryGetName(1, out var result);

        found.Should().BeTrue();
        Assert.True(found);

        result.Should().Be("Ali");
        Assert.Equal("Ali", result);
    }

    [Fact]
    public void Raise_Event()
    {
        var repo = new Mock<IUserRepository>();
        var raised = 0;
        repo.Object.Changed += (_, _) => raised++;

        // Mock üzerinden event'i biz tetikliyoruz.
        repo.Raise(x => x.Changed += null, EventArgs.Empty);

        raised.Should().Be(1);
        Assert.Equal(1, raised);
    }
}
