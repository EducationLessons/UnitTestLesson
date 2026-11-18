using FluentAssertions;
using M07.WebApp.Controllers;
using M07.WebApp.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 08 — ClaimsPrincipal ile yetkilendirme dallarını test etmek.
///
/// Üç senaryo:
///   • anonim kullanıcı   → Challenge (giriş yapmaya yönlendir),
///   • yetkisiz kullanıcı → Forbid (403),
///   • yetkili kullanıcı  → View.
/// </summary>
public class ClaimsPrincipalTests
{
    private static ProductsController CreateSut(System.Security.Claims.ClaimsPrincipal user) =>
        new(Mock.Of<IProductRepository>())
        {
            // ControllerContext üzerinden HttpContext.User'ı besliyoruz.
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user },
            },
        };

    [Fact]
    public void AdminPanel_ForAnonymousUser_ReturnsChallenge()
    {
        var sut = CreateSut(TestContextFactory.AnonymousUser());

        sut.AdminPanel().Should().BeOfType<ChallengeResult>();
    }

    [Fact]
    public void AdminPanel_ForAuthenticatedNonAdmin_ReturnsForbid()
    {
        var sut = CreateSut(TestContextFactory.AuthenticatedUser("ayse", "Sales"));

        sut.AdminPanel().Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public void AdminPanel_ForAdmin_ReturnsViewWithUserName()
    {
        var sut = CreateSut(TestContextFactory.AuthenticatedUser("ali", "Admin"));

        sut.AdminPanel().Should().BeOfType<ViewResult>()
            .Which.Model.Should().Be("ali");
    }
}
