using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NLayer.API.Controllers;
using NLayer.Core.DTOs;
using NLayer.Core.Services;

namespace NLayer.API.Tests;

/// <summary>
/// TemperatureController için unit test s?n?f?
/// Unit test class for TemperatureController
/// 
/// API Controller testleri - HTTP endpoint'lerin do?ru çal??t???n? do?rular
/// API Controller tests - Verifies HTTP endpoints work correctly
/// </summary>
public class TemperatureControllerTests
{
    // Mock servis - Gerçek servis yerine test için kullan?l?r
    // Mock service - Used for testing instead of real service
    private readonly Mock<ITemperatureConverterService> _mockService;

    // Mock logger - Gerçek logger yerine test için kullan?l?r
    // Mock logger - Used for testing instead of real logger
    private readonly Mock<ILogger<TemperatureController>> _mockLogger;

    // Test edilecek controller instance'?
    // Controller instance to be tested
    private readonly TemperatureController _controller;

    /// <summary>
    /// Constructor - Her test metodu için mock'lar ve controller'? haz?rlar
    /// Constructor - Prepares mocks and controller for each test method
    /// </summary>
    public TemperatureControllerTests()
    {
        // Mock nesneleri olu?tur
        // Create mock objects
        _mockService = new Mock<ITemperatureConverterService>();
        _mockLogger = new Mock<ILogger<TemperatureController>>();

        // Controller'? mock ba??ml?l?klarla olu?tur
        // Create controller with mock dependencies
        _controller = new TemperatureController(_mockService.Object, _mockLogger.Object);
    }

    #region GET /api/temperature/convert Tests

    /// <summary>
    /// TEST SENARYOSU 1: GET endpoint ba?ar?l? dönü?üm testi
    /// TEST SCENARIO 1: GET endpoint successful conversion test
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenCalled_ShouldReturnOkResult()
    {
        // Arrange - Mock servisin dönece?i yan?t? haz?rla
        // Arrange - Prepare response that mock service will return
        var expectedResponse = new TemperatureConversionResponseDto
        {
            Fahrenheit = 100,
            Celsius = 37.77,
            ConvertedAt = DateTime.UtcNow
        };

        // Mock servisin davran???n? ayarla - herhangi bir request için expectedResponse döndür
        // Setup mock service behavior - return expectedResponse for any request
        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsius(It.IsAny<TemperatureConversionRequestDto>()))
            .Returns(expectedResponse);

        // Act - Controller metodunu ça??r
        // Act - Call controller method
        var result = _controller.ConvertFahrenheitToCelsius(100);

        // Assert - Sonuç OkObjectResult tipinde olmal? (HTTP 200)
        // Assert - Result should be OkObjectResult type (HTTP 200)
        result.Should().BeOfType<OkObjectResult>();

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(200);

        // Dönen de?er beklenen response olmal?
        // Returned value should be expected response
        var responseValue = okResult.Value as TemperatureConversionResponseDto;
        responseValue.Should().NotBeNull();
        responseValue!.Fahrenheit.Should().Be(100);
        responseValue.Celsius.Should().Be(37.77);
    }

    /// <summary>
    /// TEST SENARYOSU 2: Servisin do?ru parametrelerle ça?r?ld???n? do?rulama
    /// TEST SCENARIO 2: Verify service is called with correct parameters
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_ShouldCallServiceWithCorrectParameters()
    {
        // Arrange
        var fahrenheit = 75.5;
        var expectedResponse = new TemperatureConversionResponseDto
        {
            Fahrenheit = fahrenheit,
            Celsius = 24.16,
            ConvertedAt = DateTime.UtcNow
        };

        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsius(It.IsAny<TemperatureConversionRequestDto>()))
            .Returns(expectedResponse);

        // Act
        _controller.ConvertFahrenheitToCelsius(fahrenheit);

        // Assert - Servisin tam olarak 1 kez ve do?ru parametreyle ça?r?ld???n? do?rula
        // Assert - Verify service was called exactly once with correct parameter
        _mockService.Verify(
            s => s.ConvertFahrenheitToCelsius(
                It.Is<TemperatureConversionRequestDto>(req => req.Fahrenheit == fahrenheit)),
            Times.Once);
    }

    /// <summary>
    /// TEST SENARYOSU 3: Farkl? Fahrenheit de?erleri için Theory testi
    /// TEST SCENARIO 3: Theory test for different Fahrenheit values
    /// </summary>
    [Theory]
    [InlineData(0, -17.77)]
    [InlineData(32, 0)]
    [InlineData(100, 37.77)]
    [InlineData(212, 100)]
    public void ConvertFahrenheitToCelsius_WithDifferentValues_ShouldReturnCorrectResults(
        double fahrenheit,
        double expectedCelsius)
    {
        // Arrange
        var expectedResponse = new TemperatureConversionResponseDto
        {
            Fahrenheit = fahrenheit,
            Celsius = expectedCelsius,
            ConvertedAt = DateTime.UtcNow
        };

        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsius(It.IsAny<TemperatureConversionRequestDto>()))
            .Returns(expectedResponse);

        // Act
        var result = _controller.ConvertFahrenheitToCelsius(fahrenheit);

        // Assert
        var okResult = result as OkObjectResult;
        var responseValue = okResult!.Value as TemperatureConversionResponseDto;
        responseValue!.Celsius.Should().Be(expectedCelsius);
    }

    /// <summary>
    /// TEST SENARYOSU 4: Servis exception f?rlatt???nda controller BadRequest dönmeli
    /// TEST SCENARIO 4: Controller should return BadRequest when service throws exception
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenServiceThrowsException_ShouldReturnBadRequest()
    {
        // Arrange - Mock servisi exception f?rlatacak ?ekilde ayarla
        // Arrange - Setup mock service to throw exception
        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsius(It.IsAny<TemperatureConversionRequestDto>()))
            .Throws(new Exception("Test exception"));

        // Act
        var result = _controller.ConvertFahrenheitToCelsius(100);

        // Assert - BadRequest dönmeli (HTTP 400)
        // Assert - Should return BadRequest (HTTP 400)
        result.Should().BeOfType<BadRequestObjectResult>();

        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult.Should().NotBeNull();
        badRequestResult!.StatusCode.Should().Be(400);
    }

    #endregion

    #region POST /api/temperature/convert Tests

    /// <summary>
    /// TEST SENARYOSU 5: POST endpoint ba?ar?l? dönü?üm testi
    /// TEST SCENARIO 5: POST endpoint successful conversion test
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsiusPost_WhenCalled_ShouldReturnOkResult()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 68 };
        var expectedResponse = new TemperatureConversionResponseDto
        {
            Fahrenheit = 68,
            Celsius = 20,
            ConvertedAt = DateTime.UtcNow
        };

        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsius(It.IsAny<TemperatureConversionRequestDto>()))
            .Returns(expectedResponse);

        // Act
        var result = _controller.ConvertFahrenheitToCelsiusPost(request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        
        var okResult = result as OkObjectResult;
        var responseValue = okResult!.Value as TemperatureConversionResponseDto;
        responseValue!.Fahrenheit.Should().Be(68);
        responseValue.Celsius.Should().Be(20);
    }

    /// <summary>
    /// TEST SENARYOSU 6: POST endpoint - geçersiz model state testi
    /// TEST SCENARIO 6: POST endpoint - invalid model state test
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsiusPost_WhenModelStateInvalid_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 100 };
        
        // Model state'i geçersiz olarak i?aretle
        // Mark model state as invalid
        _controller.ModelState.AddModelError("Fahrenheit", "Required");

        // Act
        var result = _controller.ConvertFahrenheitToCelsiusPost(request);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();

        // Servisi ça??rmamal? (model validation ba?ar?s?z oldu?u için)
        // Should not call service (because model validation failed)
        _mockService.Verify(
            s => s.ConvertFahrenheitToCelsius(It.IsAny<TemperatureConversionRequestDto>()),
            Times.Never);
    }

    /// <summary>
    /// TEST SENARYOSU 7: POST endpoint - serviste hata durumu
    /// TEST SCENARIO 7: POST endpoint - service error scenario
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsiusPost_WhenServiceFails_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 50 };

        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsius(It.IsAny<TemperatureConversionRequestDto>()))
            .Throws(new InvalidOperationException("Service error"));

        // Act
        var result = _controller.ConvertFahrenheitToCelsiusPost(request);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        
        // Logger'?n hata loglamas? yap?ld???n? do?rula
        // Verify logger logged the error
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region POST /api/temperature/convert-async Tests

    /// <summary>
    /// TEST SENARYOSU 8: Asenkron endpoint ba?ar?l? test
    /// TEST SCENARIO 8: Async endpoint successful test
    /// </summary>
    [Fact]
    public async Task ConvertFahrenheitToCelsiusAsync_WhenCalled_ShouldReturnOkResult()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 86 };
        var expectedResponse = new TemperatureConversionResponseDto
        {
            Fahrenheit = 86,
            Celsius = 30,
            ConvertedAt = DateTime.UtcNow
        };

        // Mock servisin asenkron metodunu ayarla
        // Setup mock service's async method
        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsiusAsync(It.IsAny<TemperatureConversionRequestDto>()))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _controller.ConvertFahrenheitToCelsiusAsync(request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();

        var okResult = result as OkObjectResult;
        var responseValue = okResult!.Value as TemperatureConversionResponseDto;
        responseValue!.Celsius.Should().Be(30);
    }

    /// <summary>
    /// TEST SENARYOSU 9: Asenkron endpoint - geçersiz model state
    /// TEST SCENARIO 9: Async endpoint - invalid model state
    /// </summary>
    [Fact]
    public async Task ConvertFahrenheitToCelsiusAsync_WhenModelStateInvalid_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 100 };
        _controller.ModelState.AddModelError("Test", "Error");

        // Act
        var result = await _controller.ConvertFahrenheitToCelsiusAsync(request);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();

        // Asenkron servisi ça??rmamal?
        // Should not call async service
        _mockService.Verify(
            s => s.ConvertFahrenheitToCelsiusAsync(It.IsAny<TemperatureConversionRequestDto>()),
            Times.Never);
    }

    /// <summary>
    /// TEST SENARYOSU 10: Asenkron endpoint - Theory testi
    /// TEST SCENARIO 10: Async endpoint - Theory test
    /// </summary>
    [Theory]
    [InlineData(50, 10)]
    [InlineData(77, 25)]
    [InlineData(95, 35)]
    public async Task ConvertFahrenheitToCelsiusAsync_WithDifferentValues_ShouldReturnCorrectResults(
        double fahrenheit,
        double expectedCelsius)
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = fahrenheit };
        var expectedResponse = new TemperatureConversionResponseDto
        {
            Fahrenheit = fahrenheit,
            Celsius = expectedCelsius,
            ConvertedAt = DateTime.UtcNow
        };

        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsiusAsync(It.IsAny<TemperatureConversionRequestDto>()))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _controller.ConvertFahrenheitToCelsiusAsync(request);

        // Assert
        var okResult = result as OkObjectResult;
        var responseValue = okResult!.Value as TemperatureConversionResponseDto;
        responseValue!.Celsius.Should().Be(expectedCelsius);
    }

    #endregion

    #region Logger Tests

    /// <summary>
    /// TEST SENARYOSU 11: Logger'?n ça?r?ld???n? do?rulama
    /// TEST SCENARIO 11: Verify logger is being called
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_ShouldLogRequest()
    {
        // Arrange
        var expectedResponse = new TemperatureConversionResponseDto
        {
            Fahrenheit = 100,
            Celsius = 37.77,
            ConvertedAt = DateTime.UtcNow
        };

        _mockService
            .Setup(s => s.ConvertFahrenheitToCelsius(It.IsAny<TemperatureConversionRequestDto>()))
            .Returns(expectedResponse);

        // Act
        _controller.ConvertFahrenheitToCelsius(100);

        // Assert - Logger'?n Information seviyesinde log yazd???n? do?rula
        // Assert - Verify logger wrote Information level log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    #endregion
}
