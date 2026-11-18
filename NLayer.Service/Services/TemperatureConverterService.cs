using NLayer.Service.Mapping;
using Microsoft.Extensions.Logging;
using NLayer.Core.DTOs;
using NLayer.Core.Services;

namespace NLayer.Service.Services;

/// <summary>
/// S?cakl?k dönü?türme i?lemlerini gerçekle?tiren servis s?n?f?
/// Service class that performs temperature conversion operations
/// </summary>
public class TemperatureConverterService : ITemperatureConverterService
{
    // Logger ba??ml?l??? - s?cakl?k dönü?üm i?lemlerini loglama için kullan?l?r
    // Logger dependency - used for logging temperature conversion operations
    private readonly ILogger<TemperatureConverterService> _logger;

    // IMapper ba??ml?l??? - DTO dönü?ümleri için kullan?l?r
    // IMapper dependency - used for DTO conversions
    private readonly IMapper _mapper;

    /// <summary>
    /// Constructor - Ba??ml?l?klar? dependency injection ile al?r
    /// Constructor - Receives dependencies via dependency injection
    /// </summary>
    /// <param name="logger">Loglama servisi / Logging service</param>
    /// <param name="mapper">Nesne e?leme servisi / Object mapping service</param>
    public TemperatureConverterService(ILogger<TemperatureConverterService> logger, IMapper mapper)
    {
        _logger = logger;
        _mapper = mapper;
    }

    /// <summary>
    /// Fahrenheit'tan Celsius'a s?cakl?k dönü?ümü yapar (Senkron)
    /// Converts temperature from Fahrenheit to Celsius (Synchronous)
    /// </summary>
    /// <param name="request">Fahrenheit de?erini içeren istek / Request containing Fahrenheit value</param>
    /// <returns>Dönü?türülmü? s?cakl?k bilgileri / Converted temperature information</returns>
    public TemperatureConversionResponseDto ConvertFahrenheitToCelsius(TemperatureConversionRequestDto request)
    {
        // Loglama - Dönü?üm i?leminin ba?lad???n? kaydet
        // Logging - Record that conversion operation has started
        _logger.LogInformation("Fahrenheit to Celsius conversion requested for value: {Fahrenheit}", 
            request.Fahrenheit);

        try
        {
            // Celsius hesaplama formülü: (°F - 32) × 5/9 = °C
            // Celsius calculation formula: (°F - 32) × 5/9 = °C
            double celsius = (request.Fahrenheit - 32) * 5d / 9d;

            // Yan?t nesnesini olu?tur
            // Create response object
            var response = new TemperatureConversionResponseDto
            {
                Fahrenheit = request.Fahrenheit,
                Celsius = celsius,
                ConvertedAt = DateTime.UtcNow // UTC zaman damgas? / UTC timestamp
            };

            // Ba?ar?l? dönü?ümü logla
            // Log successful conversion
            _logger.LogInformation(
                "Conversion completed successfully. {Fahrenheit}°F = {Celsius}°C", 
                request.Fahrenheit, 
                celsius);

            return response;
        }
        catch (Exception ex)
        {
            // Hata durumunda logla ve exception f?rlat
            // Log error and throw exception
            _logger.LogError(ex, 
                "Error occurred while converting temperature from Fahrenheit to Celsius");
            throw;
        }
    }

    /// <summary>
    /// Fahrenheit'tan Celsius'a s?cakl?k dönü?ümü yapar (Asenkron)
    /// Converts temperature from Fahrenheit to Celsius (Asynchronous)
    /// </summary>
    /// <param name="request">Fahrenheit de?erini içeren istek / Request containing Fahrenheit value</param>
    /// <returns>Dönü?türülmü? s?cakl?k bilgileri / Converted temperature information</returns>
    public async Task<TemperatureConversionResponseDto> ConvertFahrenheitToCelsiusAsync(
        TemperatureConversionRequestDto request)
    {
        // Loglama - Asenkron dönü?üm i?leminin ba?lad???n? kaydet
        // Logging - Record that async conversion operation has started
        _logger.LogInformation(
            "Async Fahrenheit to Celsius conversion requested for value: {Fahrenheit}", 
            request.Fahrenheit);

        // Asenkron i?lem simülasyonu (gerçek senaryoda DB veya API ça?r?s? olabilir)
        // Async operation simulation (in real scenario could be DB or API call)
        await Task.Delay(10); 

        // Senkron metodu ça??r (bu örnekte business logic ayn?)
        // Call synchronous method (business logic is same in this example)
        return ConvertFahrenheitToCelsius(request);
    }
}
