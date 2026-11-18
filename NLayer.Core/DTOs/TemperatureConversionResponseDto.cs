namespace NLayer.Core.DTOs;

/// <summary>
/// S?cakl?k dönü?türme sonucu için kullan?lan DTO
/// Temperature conversion response DTO
/// </summary>
public record TemperatureConversionResponseDto
{
    /// <summary>
    /// Fahrenheit cinsinden s?cakl?k de?eri
    /// Temperature value in Fahrenheit
    /// </summary>
    public double Fahrenheit { get; init; }

    /// <summary>
    /// Celsius cinsinden s?cakl?k de?eri
    /// Temperature value in Celsius
    /// </summary>
    public double Celsius { get; init; }

    /// <summary>
    /// Dönü?türme i?leminin yap?ld??? zaman damgas?
    /// Timestamp when the conversion was performed
    /// </summary>
    public DateTime ConvertedAt { get; init; }
}
