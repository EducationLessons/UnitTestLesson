using FluentAssertions;
using M07.WebApp.Data;
using M07.WebApp.Domain;
using M07.WebApp.Endpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 07 — "Minimal API uç noktalarını doğru seviyede test edin"
///
/// Handler ADLANDIRILMIŞ bir metot olduğu için doğrudan çağırabiliyoruz:
/// ne HttpContext'e, ne test sunucusuna ihtiyaç var.
///
/// Ancak DİKKAT: bu test ROUTING'i, MODEL BINDING'i, FİLTRELERİ ve
/// MIDDLEWARE'İ kapsamaz. Onlar için WebApplicationFactory ile
/// entegrasyon testi gerekir (Modül 09).
///
/// TypedResults kullanmak dönüş tipinin de test edilebilir olmasını sağlar.
/// </summary>
public class MinimalApiHandlerTests
{
    [Fact]
    public async Task GetStockAsync_WhenProductExists_ReturnsOkWithStock()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.GetAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Product(1, "Klavye", 750m, stock: 12));

        var result = await StockEndpoints.GetStockAsync(1, repository.Object, CancellationToken.None);

        var ok = result.Result.Should().BeOfType<Ok<StockResponse>>().Subject;
        ok.Value!.Available.Should().Be(12);
        ok.Value.IsLow.Should().BeFalse();
    }

    [Theory]
    [InlineData(4, true)]   // eşiğin altı → düşük
    [InlineData(5, false)]  // SINIR: eşik dahil → düşük DEĞİL
    [InlineData(6, false)]
    public async Task GetStockAsync_MarksLowStockAtThreshold(int stock, bool expectedIsLow)
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.GetAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Product(1, "Klavye", 750m, stock));

        var result = await StockEndpoints.GetStockAsync(1, repository.Object, CancellationToken.None);

        result.Result.Should().BeOfType<Ok<StockResponse>>()
            .Which.Value!.IsLow.Should().Be(expectedIsLow);
    }

    [Fact]
    public async Task GetStockAsync_WhenProductIsMissing_ReturnsNotFound()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.GetAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        var result = await StockEndpoints.GetStockAsync(99, repository.Object, CancellationToken.None);

        result.Result.Should().BeOfType<NotFound>();
    }
}
