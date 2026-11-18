using FluentAssertions;
using NLayer.Core;
using NLayer.Core.DTOs;
using NLayer.Service.Mapping;

namespace NLayer.Service.Tests;

public class MapperTests
{
    private readonly IMapper _mapper = new Mapper();

    [Fact]
    public void Map_ProductToProductDto_CopiesAllFields()
    {
        var product = new Product
        {
            Id = 7, CreatedDate = new DateTime(2026, 1, 2), Name = "Kalem", Stock = 10, Price = 12.5m, CategoryId = 3
        };

        var dto = _mapper.Map<ProductDto>(product);

        dto.Should().BeEquivalentTo(new ProductDto
        {
            Id = 7, CreatedDate = new DateTime(2026, 1, 2), Name = "Kalem", Stock = 10, Price = 12.5m, CategoryId = 3
        });
    }

    [Fact]
    public void Map_ProductCreateDtoToProduct_LeavesIdUnset()
    {
        var product = _mapper.Map<Product>(new ProductCreateDto { Name = "Defter", Stock = 5, Price = 20m, CategoryId = 1 });

        product.Id.Should().Be(0);
        product.Name.Should().Be("Defter");
        product.CategoryId.Should().Be(1);
    }

    [Fact]
    public void Map_ListOfProducts_MapsEveryElement()
    {
        var products = new List<Product> { new() { Id = 1, Name = "A" }, new() { Id = 2, Name = "B" } };

        var dtos = _mapper.Map<List<ProductDto>>(products);

        dtos.Select(x => x.Id).Should().Equal(1, 2);
    }

    [Fact]
    public void Map_ProductWithCategory_MapsNestedCategory()
    {
        var product = new Product { Id = 1, Name = "A", Category = new Category { Id = 9, Name = "Kırtasiye" } };

        var dto = _mapper.Map<ProductWithCategoryDto>(product);

        dto.Category.Name.Should().Be("Kırtasiye");
    }

    [Fact]
    public void Map_CategoryWithoutProducts_ReturnsEmptyProductList()
    {
        var dto = _mapper.Map<CategoryWithProductsDto>(new Category { Id = 1, Name = "Boş" });

        dto.Products.Should().BeEmpty();
    }

    [Fact]
    public void Map_NullSource_ReturnsNull()
    {
        _mapper.Map<ProductDto>(null!).Should().BeNull();
    }

    [Fact]
    public void Map_UnknownPair_Throws()
    {
        var act = () => _mapper.Map<CategoryDto>(new Product());

        act.Should().Throw<InvalidOperationException>().WithMessage("*Product -> CategoryDto*");
    }
}
