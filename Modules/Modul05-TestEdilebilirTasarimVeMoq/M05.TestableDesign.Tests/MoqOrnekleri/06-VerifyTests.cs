using FluentAssertions;
using Moq;

namespace M05.TestableDesign.Tests.MoqOrnekleri;

// 06 — Verify: "mock'a şu çağrı yapıldı mı, kaç kez?"
// Verify yalnızca GÖZLEMLENEMEYEN yan etkiler (kayıt, mail, ödeme) için kullanılır.
// Verify kendi başına bir doğrulamadır; başarısızsa MockException fırlatır.
// Bu yüzden çoğu testte ayrıca Should()/Assert gerekmez.
public class VerifyTests
{
    private static Mock<IUserRepository> RepoWithAli()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(1)).Returns(new User(1, "Ali"));
        return repo;
    }

    [Fact]
    public void Verify_Once()
    {
        var repo = RepoWithAli();

        new UserService(repo.Object).Rename(1, "Veli");

        repo.Verify(x => x.Save(It.IsAny<User>()), Times.Once);
    }

    [Fact]
    public void Verify_WithArgumentCondition()
    {
        var repo = RepoWithAli();

        new UserService(repo.Object).Rename(1, "Veli");

        repo.Verify(x => x.Save(It.Is<User>(u => u.Name == "Veli")), Times.Once);
    }

    [Fact]
    public void Verify_Never()
    {
        var repo = new Mock<IUserRepository>();   // Rename hiç çağrılmadı

        repo.Verify(x => x.Save(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public void Verify_CallCounts()
    {
        var repo = new Mock<IUserRepository>();
        repo.Object.Find(1);
        repo.Object.Find(1);
        repo.Object.Find(1);

        repo.Verify(x => x.Find(1), Times.Exactly(3));
        repo.Verify(x => x.Find(1), Times.AtLeastOnce);
        repo.Verify(x => x.Find(1), Times.AtLeast(2));
        repo.Verify(x => x.Find(1), Times.AtMost(5));
        repo.Verify(x => x.Find(1), Times.Between(1, 4, Moq.Range.Inclusive));
    }

    [Fact]
    public void Verify_FailsWhenCallWasNotMade()
    {
        var repo = new Mock<IUserRepository>();

        Action act = () => repo.Verify(x => x.Save(It.IsAny<User>()), Times.Once);

        act.Should().Throw<MockException>();                       // FluentAssertions
        Assert.Throws<MockException>(                              // native
            () => repo.Verify(x => x.Save(It.IsAny<User>()), Times.Once));
    }

    [Fact]
    public void VerifyNoOtherCalls_NothingElseWasCalled()
    {
        var repo = RepoWithAli();

        new UserService(repo.Object).Rename(1, "Veli");

        repo.Verify(x => x.Find(1), Times.Once);
        repo.Verify(x => x.Save(It.IsAny<User>()), Times.Once);
        repo.VerifyNoOtherCalls();        // listede olmayan çağrı varsa patlar
    }

    [Fact]
    public void Verifiable_And_VerifyAll()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.Find(1)).Returns(new User(1, "Ali")).Verifiable();   // "çağrılmalı" diye işaretle

        repo.Object.Find(1);

        repo.Verify();        // Verifiable() işaretli tüm setup'lar çağrıldı mı?
        repo.VerifyAll();     // (alternatif) HER setup çağrıldı mı?
    }
}
