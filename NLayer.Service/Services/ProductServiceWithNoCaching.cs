using NLayer.Service.Mapping;
using NLayer.Core;
using NLayer.Core.DTOs;
using NLayer.Core.Repositories;
using NLayer.Core.Services;
using NLayer.Core.UnitOfWorks;

namespace NLayer.Service.Services;

public class ProductServiceWithNoCaching : Service<Product>, IProductService
{
    private readonly IMapper _mapper;
    private readonly IProductRepository _productRepository;

    public ProductServiceWithNoCaching(IGenericRepository<Product> repository, IUnitOfWork unitOfWork, IMapper mapper,
        IProductRepository productRepository) : base(repository, unitOfWork)
    {
        _mapper = mapper;
        _productRepository = productRepository;
    }

    public async Task<CustomResponseDto<List<ProductWithCategoryDto>>> GetProductsWitCategory()
    {
        var products = await _productRepository.GetProductsWitCategory();

        var productsDto = _mapper.Map<List<ProductWithCategoryDto>>(products);
        return CustomResponseDto<List<ProductWithCategoryDto>>.Success(200, productsDto);
    }
}