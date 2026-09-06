using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 08 — "TempData ve ClaimsPrincipal'ı kontrol et"
///
/// Controller unit testinde ASP.NET altyapısı ÇALIŞMAZ. TempData ve User
/// gibi bağlam nesnelerini SENARYONUN GEREKTİRDİĞİ KADAR elle kurarız.
///
/// ALTIN KURAL: üretimdeki kimlik doğrulama yığınının tamamını unit teste
/// kopyalamayın. Sadece ihtiyaç duyulan claim'leri verin.
/// Tam yığını gerçekten test etmek istiyorsanız o bir ENTEGRASYON testidir (Modül 09).
/// </summary>
public static class TestContextFactory
{
    /// <summary>Bellek içi TempData sözlüğü üretir.</summary>
    public static ITempDataDictionary CreateTempData() =>
        new TempDataDictionary(new DefaultHttpContext(), new NullTempDataProvider());

    /// <summary>Verilen isim ve rollerle kimliği doğrulanmış bir kullanıcı üretir.</summary>
    public static ClaimsPrincipal AuthenticatedUser(string name, params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, name) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        // authenticationType parametresini VERMEK ZORUNLUDUR;
        // aksi halde IsAuthenticated false döner. Klasik bir tuzaktır.
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "TestAuth"));
    }

    /// <summary>Kimliği doğrulanmamış (anonim) kullanıcı.</summary>
    public static ClaimsPrincipal AnonymousUser() => new(new ClaimsIdentity());

    private sealed class NullTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object?> LoadTempData(HttpContext context) =>
            new Dictionary<string, object?>();

        public void SaveTempData(HttpContext context, IDictionary<string, object?> values) { }
    }
}
