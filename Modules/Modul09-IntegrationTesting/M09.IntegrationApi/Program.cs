using M09.IntegrationApi.Background;
using M09.IntegrationApi.Data;
using M09.IntegrationApi.Endpoints;
using M09.IntegrationApi.External;
using M09.IntegrationApi.Messaging;
using M09.IntegrationApi.Repositories;
using M09.IntegrationApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- Veritabanı -------------------------------------------------------------
// Üretimde SQL Server/PostgreSQL olurdu. Testte bu kayıt DEĞİŞTİRİLECEK
// (ConfigureTestServices), üretim kodunu hiç değiştirmeden.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=books.db"));

// --- Katmanlar: Endpoint → Service → Repository → DbContext -----------------
// Endpoint'lerde iş mantığı YOK; kurallar BookService'te, sorgular BookRepository'de.
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<IBookPriceService, BookPriceService>();

// --- Mesaj kuyruğu ----------------------------------------------------------
// BookService yalnızca IQueueService'i bilir; gerçek implementasyon RabbitMQ.
// Bağlantı ilk mesajda açılır. Testte bu kayıt DEĞİŞTİRİLİR (ConfigureTestServices).
builder.Services.AddSingleton<IQueueService>(_ => new RabbitMqQueueService(
    builder.Configuration["RabbitMq:ConnectionString"] ?? "amqp://guest:guest@localhost:5672"));

// --- Dış servis -------------------------------------------------------------
builder.Services.AddHttpClient<ICurrencyClient, HttpCurrencyClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Currency:BaseAddress"] ?? "https://kur.ornek/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// --- Arka plan servisi (KONU 08) -------------------------------------------
// Zaman soyutlaması DI'dan gelir; testte FakeTimeProvider ile DEĞİŞTİRİLİR.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IReservationCleaner, ExpiredReservationCleaner>();
builder.Services.AddSingleton<ReservationCleanupStatus>();
builder.Services.AddHostedService<ReservationCleanupService>();

// --- Kimlik doğrulama / yetkilendirme --------------------------------------
builder.Services.AddAuthentication();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

var app = builder.Build();

// --- Tarayıcı yüzü (KONU 10) -----------------------------------------------
// wwwroot/index.html: uçtan uca (E2E) Playwright testlerinin sürdüğü küçük sayfa.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapBookEndpoints();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/health/reservation-cleanup", (ReservationCleanupStatus status) =>
    TypedResults.Ok(new ReservationCleanupStatusResponse(
        status.CompletedRuns, status.LastRemovedCount, status.LastRunAtUtc)));

app.Run();

// KONU 03 — WebApplicationFactory<TEntryPoint> için giriş noktası.
//
// Top-level statements kullanan projelerde Program sınıfı 'internal' üretilir.
// Test projesinden erişebilmek için partial olarak yeniden bildiriyoruz.
// (Alternatif: InternalsVisibleTo.)
public partial class Program;
