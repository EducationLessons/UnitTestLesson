using NLayer.Core.DTOs;

namespace NLayer.Core.Services;

/// <summary>
/// S?cakl?k dönü?türme i?lemleri için servis arayüzü
/// Service interface for temperature conversion operations
/// </summary>
public interface ITemperatureConverterService
{
    /// <summary>
    /// Fahrenheit'tan Celsius'a s?cakl?k dönü?ümü yapar
    /// Converts temperature from Fahrenheit to Celsius
    /// </summary>
    /// <param name="request">Fahrenheit de?erini içeren istek nesnesi / Request object containing Fahrenheit value</param>
    /// <returns>Dönü?türülmü? s?cakl?k bilgilerini içeren yan?t / Response containing converted temperature information</returns>
    TemperatureConversionResponseDto ConvertFahrenheitToCelsius(TemperatureConversionRequestDto request);

    /// <summary>
    /// Asenkron olarak Fahrenheit'tan Celsius'a s?cakl?k dönü?ümü yapar
    /// Asynchronously converts temperature from Fahrenheit to Celsius
    /// </summary>
    /// <param name="request">Fahrenheit de?erini içeren istek nesnesi / Request object containing Fahrenheit value</param>
    /// <returns>Dönü?türülmü? s?cakl?k bilgilerini içeren yan?t / Response containing converted temperature information</returns>
    Task<TemperatureConversionResponseDto> ConvertFahrenheitToCelsiusAsync(TemperatureConversionRequestDto request);
}
