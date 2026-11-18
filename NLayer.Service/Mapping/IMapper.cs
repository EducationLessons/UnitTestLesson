namespace NLayer.Service.Mapping;

public interface IMapper
{
    TDestination Map<TDestination>(object source);
}
