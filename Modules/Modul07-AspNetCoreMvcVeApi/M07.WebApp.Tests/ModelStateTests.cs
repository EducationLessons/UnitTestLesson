using FluentAssertions;
using M07.WebApp.Controllers;
using M07.WebApp.Data;
using M07.WebApp.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 04 — "ModelState ve doğrulama dallarını test et"
///
/// Controller UNIT testinde model binding ÇALIŞMAZ; dolayısıyla ModelState
/// otomatik dolmaz. Geçersiz istek davranışını test etmek için hatayı
/// ELLE ekleriz. Bu, controller'ın "geçersizse ne yapıyor?" dalını doğrular.
///
/// DİKKAT: doğrulama KURALLARININ doğruluğu burada test edilmez —
/// o, ValidatorTests'in işidir. Burada yalnızca AKIŞ test edilir.
/// </summary>
public class ModelStateTests
{
    [Fact]
    public async Task Create_WhenModelStateIsInvalid_ReturnsViewWithSubmittedData()
    {
        // Arrange
        var repository = new Mock<IProductRepository>();
        var sut = new ProductsController(repository.Object);

        // Model binding olmadığı için hatayı biz ekliyoruz.
        sut.ModelState.AddModelError(nameof(CreateProductRequest.Name), "Ürün adı zorunludur.");

        var request = new CreateProductRequest { Name = "", Price = 100m, Stock = 5 };

        // Act
        var result = await sut.Create(request, CancellationToken.None);

        // Assert — form GİRİLEN VERİYLE geri dönmeli (kullanıcı yeniden yazmasın).
        var view = result.Should().BeOfType<ViewResult>().Subject;
        view.Model.Should().BeSameAs(request);

        // Ve hiçbir şey KAYDEDİLMEMELİ.
        repository.Verify(
            x => x.AddAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_WhenBusinessRuleFails_AddsModelErrorAndReturnsView()
    {
        var repository = new Mock<IProductRepository>();
        var sut = new ProductsController(repository.Object);

        // ModelState geçerli; ama İŞ KURALI (fiyat üst sınırı) ihlal ediliyor.
        var request = new CreateProductRequest
        {
            Name = "Çok Pahalı Ürün",
            Price = 2_000_000m,
            Stock = 1,
        };

        var result = await sut.Create(request, CancellationToken.None);

        result.Should().BeOfType<ViewResult>();

        sut.ModelState.IsValid.Should().BeFalse();
        sut.ModelState[nameof(CreateProductRequest.Price)]!.Errors
            .Should().ContainSingle()
            .Which.ErrorMessage.Should().Contain("üzerinde olamaz");
    }

    [Fact]
    public async Task Create_WhenValid_SetsTempDataSuccessMessage()
    {
        var repository = new Mock<IProductRepository>();
        repository
            .Setup(x => x.AddAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Domain.Product(1, "Klavye", 750m, 10));

        var sut = new ProductsController(repository.Object)
        {
            TempData = TestContextFactory.CreateTempData(),
        };

        await sut.Create(new CreateProductRequest { Name = "Klavye", Price = 750m, Stock = 10 },
            CancellationToken.None);

        // TempData da kullanıcıya verilen bir SÖZDÜR; test edilebilir.
        sut.TempData["Success"].Should().Be("'Klavye' eklendi.");
    }
}
