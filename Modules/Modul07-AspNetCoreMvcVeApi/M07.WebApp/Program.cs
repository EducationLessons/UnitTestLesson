using FluentValidation;
using M07.WebApp.Data;
using M07.WebApp.Endpoints;
using M07.WebApp.Validation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
builder.Services.AddScoped<IValidator<M07.WebApp.Models.CreateProductRequest>, CreateProductRequestValidator>();

var app = builder.Build();

app.MapDefaultControllerRoute();
app.MapStockEndpoints();

app.Run();

/// <summary>
/// WebApplicationFactory&lt;Program&gt; kullanabilmek için Program sınıfını
/// test projesine görünür kılıyoruz (bkz. Modül 09).
/// </summary>
public partial class Program;
