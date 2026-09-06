using M10.ContainerApi.Caching;
using M10.ContainerApi.Data;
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

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.MapGet("/api/tickets/{reference}", async (
    string reference, TicketService service, CancellationToken cancellationToken) =>
{
    var ticket = await service.GetByReferenceAsync(reference, cancellationToken);
    return ticket is null ? Results.NotFound() : Results.Ok(ticket);
});

app.Run();

public partial class Program;
