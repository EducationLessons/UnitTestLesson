using M10.ContainerApi.Caching;
using M10.ContainerApi.Data;
using M10.ContainerApi.Domain;
using M10.ContainerApi.Endpoints;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TicketDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")
                      ?? "Host=localhost;Database=tickets;Username=postgres;Password=postgres"));

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379"));

builder.Services.AddScoped<ITicketCache, RedisTicketCache>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

// KONU 07 — Aspire ile çalışırken veritabanı boş bir container olarak gelir.
// Migration'ları uygulama başlarken uygulamak sadece bu bayrakla açılır;
// Testcontainers testleri migration'ı kendi fixture'ında yapar.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<TicketDbContext>().Database.MigrateAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.MapGet("/api/tickets/{reference}", async (
    string reference, TicketService service, CancellationToken cancellationToken) =>
{
    var ticket = await service.GetByReferenceAsync(reference, cancellationToken);
    return ticket is null ? Results.NotFound() : Results.Ok(ticket);
});

app.MapPost("/api/tickets", async (
    CreateTicketRequest request, TicketService service, TimeProvider clock, CancellationToken cancellationToken) =>
{
    var ticket = await service.CreateAsync(new Ticket
    {
        Reference = request.Reference,
        Subject = request.Subject,
        CustomerEmail = request.CustomerEmail,
        Priority = request.Priority,
        CreatedAt = clock.GetUtcNow(),
        Tags = request.Tags ?? [],
    }, cancellationToken);

    return Results.Created($"/api/tickets/{ticket.Reference}", ticket);
});

app.Run();

/// <summary>Yeni destek talebi isteği.</summary>
public sealed record CreateTicketRequest(
    string Reference,
    string Subject,
    string CustomerEmail,
    TicketPriority Priority,
    List<string>? Tags);

public partial class Program;
