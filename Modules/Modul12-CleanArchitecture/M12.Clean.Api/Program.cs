using M12.Clean.Api;
using M12.Clean.Api.Endpoints;
using M12.Clean.Application;
using M12.Clean.Infrastructure;
using M12.Clean.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Default") ?? "Data Source=clean.db");
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (app.Environment.IsDevelopment()) SeedData.Seed(db);
}

app.UseExceptionHandler();
app.MapOrderEndpoints();
app.Run();

// WebApplicationFactory<Program> için giriş noktası.
public partial class Program;
