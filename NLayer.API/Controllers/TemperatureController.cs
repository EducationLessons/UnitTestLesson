using Microsoft.AspNetCore.Mvc;
using NLayer.Core.DTOs;
using NLayer.Core.Services;

namespace NLayer.API.Controllers;

/// <summary>
/// S?cakl?k dönü?türme i?lemleri için API Controller
/// API Controller for temperature conversion operations
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class TemperatureController : ControllerBase
{
    // S?cakl?k dönü?türme servisi ba??ml?l???
    // Temperature converter service dependency
    private readonly ITemperatureConverterService _temperatureConverterService;

    // Logger ba??ml?l??? - API isteklerini loglama için
    // Logger dependency - for logging API requests
    private readonly ILogger<TemperatureController> _logger;

    /// <summary>
    /// Constructor - Ba??ml?l?klar? dependency injection ile al?r
    /// Constructor - Receives dependencies via dependency injection
    /// </summary>
    /// <param name="temperatureConverterService">S?cakl?k dönü?türme servisi / Temperature conversion service</param>
    /// <param name="logger">Loglama servisi / Logging service</param>
    public TemperatureController(
        ITemperatureConverterService temperatureConverterService,
        ILogger<TemperatureController> logger)
    {
        _temperatureConverterService = temperatureConverterService;
        _logger = logger;
    }

    /// <summary>
    /// Fahrenheit'tan Celsius'a s?cakl?k dönü?ümü yapar (GET endpoint)
    /// Converts temperature from Fahrenheit to Celsius (GET endpoint)
    /// </summary>
    /// <param name="fahrenheit">Fahrenheit cinsinden s?cakl?k de?eri / Temperature value in Fahrenheit</param>
    /// <returns>Dönü?türülmü? s?cakl?k bilgileri / Converted temperature information</returns>
    /// <response code="200">Ba?ar?l? dönü?üm / Successful conversion</response>
    /// <response code="400">Geçersiz parametre / Invalid parameter</response>
    [HttpGet("convert")]
    [ProducesResponseType(typeof(TemperatureConversionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult ConvertFahrenheitToCelsius([FromQuery] double fahrenheit)
    {
        // API endpoint'ine gelen iste?i logla
        // Log incoming request to API endpoint
        _logger.LogInformation("GET /api/temperature/convert called with fahrenheit: {Fahrenheit}", 
            fahrenheit);

        try
        {
            // Request DTO'sunu olu?tur
            // Create request DTO
            var request = new TemperatureConversionRequestDto 
            { 
                Fahrenheit = fahrenheit 
            };

            // Servisi ça??r ve dönü?ümü gerçekle?tir
            // Call service and perform conversion
            var result = _temperatureConverterService.ConvertFahrenheitToCelsius(request);

            // Ba?ar?l? yan?t? döndür (HTTP 200)
            // Return successful response (HTTP 200)
            return Ok(result);
        }
        catch (Exception ex)
        {
            // Hata durumunda logla ve BadRequest döndür (HTTP 400)
            // Log error and return BadRequest (HTTP 400)
            _logger.LogError(ex, "Error in ConvertFahrenheitToCelsius endpoint");
            return BadRequest(new { error = "Temperature conversion failed", message = ex.Message });
        }
    }

    /// <summary>
    /// Fahrenheit'tan Celsius'a s?cakl?k dönü?ümü yapar (POST endpoint)
    /// Converts temperature from Fahrenheit to Celsius (POST endpoint)
    /// </summary>
    /// <param name="request">Dönü?üm iste?i / Conversion request</param>
    /// <returns>Dönü?türülmü? s?cakl?k bilgileri / Converted temperature information</returns>
    /// <response code="200">Ba?ar?l? dönü?üm / Successful conversion</response>
    /// <response code="400">Geçersiz istek / Invalid request</response>
    [HttpPost("convert")]
    [ProducesResponseType(typeof(TemperatureConversionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult ConvertFahrenheitToCelsiusPost([FromBody] TemperatureConversionRequestDto request)
    {
        // API endpoint'ine gelen POST iste?ini logla
        // Log incoming POST request to API endpoint
        _logger.LogInformation("POST /api/temperature/convert called with request: {@Request}", 
            request);

        try
        {
            // Model validation kontrolü
            // Model validation check
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid model state for temperature conversion request");
                return BadRequest(ModelState);
            }

            // Servisi ça??r ve dönü?ümü gerçekle?tir
            // Call service and perform conversion
            var result = _temperatureConverterService.ConvertFahrenheitToCelsius(request);

            // Ba?ar?l? yan?t? döndür (HTTP 200)
            // Return successful response (HTTP 200)
            return Ok(result);
        }
        catch (Exception ex)
        {
            // Hata durumunda logla ve BadRequest döndür (HTTP 400)
            // Log error and return BadRequest (HTTP 400)
            _logger.LogError(ex, "Error in ConvertFahrenheitToCelsiusPost endpoint");
            return BadRequest(new { error = "Temperature conversion failed", message = ex.Message });
        }
    }

    /// <summary>
    /// Asenkron olarak Fahrenheit'tan Celsius'a s?cakl?k dönü?ümü yapar
    /// Asynchronously converts temperature from Fahrenheit to Celsius
    /// </summary>
    /// <param name="request">Dönü?üm iste?i / Conversion request</param>
    /// <returns>Dönü?türülmü? s?cakl?k bilgileri / Converted temperature information</returns>
    /// <response code="200">Ba?ar?l? dönü?üm / Successful conversion</response>
    /// <response code="400">Geçersiz istek / Invalid request</response>
    [HttpPost("convert-async")]
    [ProducesResponseType(typeof(TemperatureConversionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConvertFahrenheitToCelsiusAsync(
        [FromBody] TemperatureConversionRequestDto request)
    {
        // Asenkron API endpoint'ine gelen iste?i logla
        // Log incoming request to async API endpoint
        _logger.LogInformation("POST /api/temperature/convert-async called with request: {@Request}", 
            request);

        try
        {
            // Model validation kontrolü
            // Model validation check
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid model state for async temperature conversion request");
                return BadRequest(ModelState);
            }

            // Servisi asenkron olarak ça??r
            // Call service asynchronously
            var result = await _temperatureConverterService.ConvertFahrenheitToCelsiusAsync(request);

            // Ba?ar?l? yan?t? döndür (HTTP 200)
            // Return successful response (HTTP 200)
            return Ok(result);
        }
        catch (Exception ex)
        {
            // Hata durumunda logla ve BadRequest döndür (HTTP 400)
            // Log error and return BadRequest (HTTP 400)
            _logger.LogError(ex, "Error in ConvertFahrenheitToCelsiusAsync endpoint");
            return BadRequest(new { error = "Temperature conversion failed", message = ex.Message });
        }
    }
}
