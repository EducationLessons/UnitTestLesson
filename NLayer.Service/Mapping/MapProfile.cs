using NLayer.Core;
using NLayer.Core.DTOs;

namespace NLayer.Service.Mapping;

// AutoMapper yerine elle yazılmış eşlemeler.
// AutoMapper 15+ ticari lisanslıdır; ücretsiz 14.x ve öncesinde yüksek seviyeli DoS açıkları vardır.
public static class MapProfile
{
    public static ProductDto ToDto(this Product product) => new()
    {
        Id = product.Id,
        CreatedDate = product.CreatedDate,
        Name = product.Name,
        Stock = product.Stock,
        Price = product.Price,
        CategoryId = product.CategoryId
    };

    public static Product ToEntity(this ProductDto dto) => new()
    {
        Id = dto.Id,
        CreatedDate = dto.CreatedDate,
        Name = dto.Name,
        Stock = dto.Stock,
        Price = dto.Price,
        CategoryId = dto.CategoryId
    };

    public static CategoryDto ToDto(this Category category) => new()
    {
        Id = category.Id,
        CreatedDate = category.CreatedDate,
        Name = category.Name
    };

    public static Category ToEntity(this CategoryDto dto) => new()
    {
        Id = dto.Id,
        CreatedDate = dto.CreatedDate,
        Name = dto.Name
    };

    public static ProductFeatureDto ToDto(this ProductFeature feature) => new()
    {
        Id = feature.Id,
        Color = feature.Color,
        Height = feature.Height,
        Width = feature.Width,
        ProductId = feature.ProductId
    };

    public static ProductFeature ToEntity(this ProductFeatureDto dto) => new()
    {
        Id = dto.Id,
        Color = dto.Color,
        Height = dto.Height,
        Width = dto.Width,
        ProductId = dto.ProductId
    };

    public static Product ToEntity(this ProductUpdateDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Stock = dto.Stock,
        Price = dto.Price,
        CategoryId = dto.CategoryId
    };

    public static Product ToEntity(this ProductCreateDto dto) => new()
    {
        Name = dto.Name,
        Stock = dto.Stock,
        Price = dto.Price,
        CategoryId = dto.CategoryId
    };

    public static ProductWithCategoryDto ToWithCategoryDto(this Product product) => new()
    {
        Id = product.Id,
        CreatedDate = product.CreatedDate,
        Name = product.Name,
        Stock = product.Stock,
        Price = product.Price,
        CategoryId = product.CategoryId,
        Category = product.Category?.ToDto()
    };

    public static CategoryWithProductsDto ToWithProductsDto(this Category category) => new()
    {
        Id = category.Id,
        CreatedDate = category.CreatedDate,
        Name = category.Name,
        Products = category.Products?.Select(p => p.ToDto()).ToList() ?? []
    };
}
