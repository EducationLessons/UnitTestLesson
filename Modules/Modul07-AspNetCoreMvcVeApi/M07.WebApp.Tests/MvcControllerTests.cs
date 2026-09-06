using FluentAssertions;
using M07.WebApp.Controllers;
using M07.WebApp.Data;
using M07.WebApp.Domain;
using M07.WebApp.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 02–03 — "Controller aksiyonlarını senaryoya göre test et" ve
///              "ActionResult sözleşmesini doğrula"
///
/// Controller'ın SÖZLEŞMESİ şunlardır:
///   • dönen SONUÇ TİPİ (ViewResult / RedirectToActionResult / NotFoundResult ...),
///   • VIEW MODELİ,
///   • ROTA DEĞERLERİ,
///   • durum kodu.
///
/// Kapsanacak senaryolar: başarı, kaynak yok, geçersiz girdi, iş kuralı ihlali.
/// </summary>
public class MvcControllerTests
{
    private static Mock<IProductRepository> RepositoryWith(params Product[] products)
    {
        var repository = new Mock<IProductRepository>();

        repository
            .Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(products);

        foreach (var product in products)
        {
            repository
                .Setup(x => x.GetAsync(product.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);
        }

        return repository;
    }

    [Fact]
    public async Task Index_ReturnsViewWithProductViewModels()
    {
        // Arrange
        var repository = RepositoryWith(
            new Product(1, "Mekanik Klavye", 750m, 10),
            new Product(2, "Kablosuz Mouse", 250m, 25));

        var sut = new ProductsController(repository.Object);

        // Act
        var result = await sut.Index(CancellationToken.None);

        // Assert — SONUÇ TİPİ + MODEL
        var view = result.Should().BeOfType<ViewResult>().Subject;
        var model = view.Model.Should().BeAssignableTo<IReadOnlyList<ProductViewModel>>().Subject;

        model.Should().HaveCount(2);
        model[0].Name.Should().Be("Mekanik Klavye");
    }

    [Fact]
    public async Task Details_WhenProductExists_ReturnsViewWithModel()
    {
        var repository = RepositoryWith(new Product(7, "Monitör", 5_000m, 3));
        var sut = new ProductsController(repository.Object);

        var result = await sut.Details(7, CancellationToken.None);

        var view = result.Should().BeOfType<ViewResult>().Subject;
        view.Model.Should().BeOfType<ProductViewModel>()
            .Which.Id.Should().Be(7);
    }

    [Fact]
    public async Task Details_WhenProductIsMissing_ReturnsNotFound()
    {
        // "Kaynak yok" senaryosu — en sık unutulan yol.
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.GetAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        var sut = new ProductsController(repository.Object);

        var result = await sut.Details(999, CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Create_WhenSuccessful_RedirectsToDetailsWithRouteValues()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.AddAsync("Yeni Ürün", 100m, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Product(42, "Yeni Ürün", 100m, 5));

        var sut = new ProductsController(repository.Object)
        {
            // TempData kullanan aksiyonlar için sağlayıcı gerekir (aşağıda ayrıntısı var).
            TempData = TestContextFactory.CreateTempData(),
        };

        var request = new CreateProductRequest { Name = "Yeni Ürün", Price = 100m, Stock = 5 };

        var result = await sut.Create(request, CancellationToken.None);

        // ROTA DEĞERLERİ de sözleşmenin parçasıdır.
        var redirect = result.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should().Be(nameof(ProductsController.Details));
        redirect.RouteValues!["id"].Should().Be(42);
    }

    [Fact]
    public async Task Delete_WhenProductIsMissing_ReturnsNotFound()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var sut = new ProductsController(repository.Object)
        {
            TempData = TestContextFactory.CreateTempData(),
        };

        var result = await sut.Delete(5, CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public void Create_Get_ReturnsEmptyForm()
    {
        var sut = new ProductsController(Mock.Of<IProductRepository>());

        var result = sut.Create();

        result.Should().BeOfType<ViewResult>()
            .Which.Model.Should().BeOfType<CreateProductRequest>();
    }
}
