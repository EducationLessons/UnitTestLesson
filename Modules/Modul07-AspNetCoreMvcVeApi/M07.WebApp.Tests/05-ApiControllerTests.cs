using FluentAssertions;
using M07.WebApp.Controllers;
using M07.WebApp.Data;
using M07.WebApp.Domain;
using M07.WebApp.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 06 — "API controller CRUD sözleşmesini test et"
///
/// Doğrulanan: durum kodu, gövde, oluşturulan kaynağın rotası,
/// eksik kaynak davranışı ve doğrulama hatası.
/// Doğrulanmayan: repository'nin kaç kez çağrıldığı gibi iç detaylar.
/// </summary>
public class ApiControllerTests
{
    [Fact]
    public async Task GetAll_ReturnsOkWithAllProducts()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Product(1, "Klavye", 750m, 10)]);

        var sut = new ProductsApiController(repository.Object);

        var result = await sut.GetAll(CancellationToken.None);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(StatusCodes.Status200OK);
        ok.Value.Should().BeAssignableTo<IReadOnlyList<ProductViewModel>>()
            .Which.Should().ContainSingle();
    }

    [Fact]
    public async Task GetById_WhenMissing_ReturnsNotFound()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.GetAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        var sut = new ProductsApiController(repository.Object);

        var result = await sut.GetById(404, CancellationToken.None);

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtActionWithLocationRoute()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.AddAsync("Klavye", 750m, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Product(11, "Klavye", 750m, 10));

        var sut = new ProductsApiController(repository.Object);

        var result = await sut.Create(
            new CreateProductRequest { Name = "Klavye", Price = 750m, Stock = 10 },
            CancellationToken.None);

        // 201 Created + Location başlığını üreten rota bilgisi.
        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.StatusCode.Should().Be(StatusCodes.Status201Created);
        created.ActionName.Should().Be(nameof(ProductsApiController.GetById));
        created.RouteValues!["id"].Should().Be(11);
        created.Value.Should().BeOfType<ProductViewModel>().Which.Id.Should().Be(11);
    }

    [Fact]
    public async Task Create_WithInvalidPrice_ReturnsBadRequestWithProblemDetails()
    {
        var sut = new ProductsApiController(Mock.Of<IProductRepository>());

        var result = await sut.Create(
            new CreateProductRequest { Name = "Klavye", Price = 0m, Stock = 1 },
            CancellationToken.None);

        var badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        badRequest.Value.Should().BeOfType<ValidationProblemDetails>()
            .Which.Errors.Should().ContainKey("Price");
    }

    [Fact]
    public async Task Update_WhenProductExists_ReturnsNoContent()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.UpdateAsync(1, "Yeni Ad", 800m, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var sut = new ProductsApiController(repository.Object);

        var result = await sut.Update(
            1, new UpdateProductRequest { Name = "Yeni Ad", Price = 800m, Stock = 5 },
            CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_IsIdempotentInContract_ReturnsNotFoundForMissingResource()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var sut = new ProductsApiController(repository.Object);

        (await sut.Delete(1, CancellationToken.None)).Should().BeOfType<NotFoundResult>();
    }
}
