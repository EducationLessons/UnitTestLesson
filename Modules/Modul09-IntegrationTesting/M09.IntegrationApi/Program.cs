using M09.IntegrationApi.Data;
using M09.IntegrationApi.Endpoints;
using M09.IntegrationApi.External;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- Veritabanı -------------------------------------------------------------
// Üretimde SQL Server/PostgreSQL olurdu. Testte bu kayıt DEĞİŞTİRİLECEK
// (ConfigureTestServices), üretim kodunu hiç değiştirmeden.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=books.db"));

// --- Dış servis -------------------------------------------------------------
builder.Services.AddHttpClient<ICurrencyClient, HttpCurrencyClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Currency:BaseAddress"] ?? "https://kur.ornek/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// --- Kimlik doğrulama / yetkilendirme --------------------------------------
builder.Services.AddAuthentication();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapBookEndpoints();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.Run();

/// <summary>
/// KONU 03 — WebApplicationFactory&lt;TEntryPoint&gt; için giriş noktası.
///
/// Top-level statements kullanan projelerde Program sınıfı 'internal' üretilir.
/// Test projesinden erişebilmek için partial olarak yeniden bildiriyoruz.
/// (Alternatif: InternalsVisibleTo.)
/// </summary>
public partial class Program;
