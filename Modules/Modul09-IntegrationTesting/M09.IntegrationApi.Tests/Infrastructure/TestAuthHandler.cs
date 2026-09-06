using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace M09.IntegrationApi.Tests.Infrastructure;

/// <summary>
/// KONU 04 — "Test ortamı için servisleri değiştir": TEST KİMLİK DOĞRULAMA ŞEMASI
///
/// Korumalı uç noktaları test etmek için üretimdeki OAuth/OIDC yığınını
/// ayağa kaldırmak hem yavaş hem kırılgandır. Onun yerine, isteğin
/// başlıklarına bakıp istenen claim'leri üreten küçük bir şema kullanırız.
///
/// Kullanım:
///   client.DefaultRequestHeaders.Add("X-Test-Roles", "Admin");
/// </summary>
public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "TestScheme";

    /// <summary>Bu başlık yoksa istek ANONİM sayılır.</summary>
    public const string RolesHeader = "X-Test-Roles";

    /// <summary>Kullanıcı adını belirlemek için opsiyonel başlık.</summary>
    public const string UserHeader = "X-Test-User";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(RolesHeader, out var roleHeader))
        {
            // Başlık yoksa kimlik doğrulanmamış sayılır → 401 alırız.
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var userName = Request.Headers.TryGetValue(UserHeader, out var user)
            ? user.ToString()
            : "test-kullanici";

        var claims = new List<Claim> { new(ClaimTypes.Name, userName) };

        claims.AddRange(roleHeader.ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
