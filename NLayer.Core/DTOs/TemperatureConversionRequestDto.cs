namespace NLayer.Core.DTOs;

/// <summary>
/// S?cakl?k dönü?türme iste?i için kullan?lan DTO
/// Temperature conversion request DTO
/// </summary>
public record TemperatureConversionRequestDto
{
    /// <summary>
    /// Fahrenheit cinsinden s?cakl?k de?eri
    /// Temperature value in Fahrenheit
    /// </summary>
    public double Fahrenheit { get; init; }
}
