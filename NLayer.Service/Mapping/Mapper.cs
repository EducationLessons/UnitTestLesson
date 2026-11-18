using System.Collections;
using NLayer.Core;
using NLayer.Core.DTOs;

namespace NLayer.Service.Mapping;

// Generic servisler (ServiceWithDto<Entity, Dto>) tipi derleme anında bilmediği için
// MapProfile'daki elle yazılmış eşlemeleri (kaynak, hedef) tip çiftine göre seçer.
public sealed class Mapper : IMapper
{
    private static readonly Dictionary<(Type Source, Type Destination), Func<object, object>> Maps = new()
    {
        [(typeof(Product), typeof(ProductDto))] = s => ((Product)s).ToDto(),
        [(typeof(ProductDto), typeof(Product))] = s => ((ProductDto)s).ToEntity(),
        [(typeof(Category), typeof(CategoryDto))] = s => ((Category)s).ToDto(),
        [(typeof(CategoryDto), typeof(Category))] = s => ((CategoryDto)s).ToEntity(),
        [(typeof(ProductFeature), typeof(ProductFeatureDto))] = s => ((ProductFeature)s).ToDto(),
        [(typeof(ProductFeatureDto), typeof(ProductFeature))] = s => ((ProductFeatureDto)s).ToEntity(),
        [(typeof(ProductUpdateDto), typeof(Product))] = s => ((ProductUpdateDto)s).ToEntity(),
        [(typeof(ProductCreateDto), typeof(Product))] = s => ((ProductCreateDto)s).ToEntity(),
        [(typeof(Product), typeof(ProductWithCategoryDto))] = s => ((Product)s).ToWithCategoryDto(),
        [(typeof(Category), typeof(CategoryWithProductsDto))] = s => ((Category)s).ToWithProductsDto()
    };

    public TDestination Map<TDestination>(object source)
    {
        if (source is null) return default!;

        return (TDestination)Map(source, typeof(TDestination));
    }

    private static object Map(object source, Type destinationType)
    {
        if (Maps.TryGetValue((source.GetType(), destinationType), out var map)) return map(source);

        // List<T> ve IEnumerable<T> hedefleri: her eleman ayrı ayrı eşlenir.
        if (source is IEnumerable items && destinationType.IsGenericType &&
            destinationType.GetGenericTypeDefinition() is var definition &&
            (definition == typeof(List<>) || definition == typeof(IEnumerable<>)))
        {
            var elementType = destinationType.GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
            foreach (var item in items) list.Add(item is null ? null : Map(item, elementType));
            return list;
        }

        throw new InvalidOperationException(
            $"{source.GetType().Name} -> {destinationType.Name} için eşleme tanımlı değil.");
    }
}
