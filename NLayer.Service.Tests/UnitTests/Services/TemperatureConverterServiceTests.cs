using NLayer.Service.Mapping;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NLayer.Core.DTOs;
using NLayer.Service.Services;

namespace NLayer.Service.Tests;

/// <summary>
/// TemperatureConverterService için unit test s?n?f?
/// Unit test class for TemperatureConverterService
/// 
/// xUnit Test Framework kullan?larak yaz?lm??t?r
/// Written using xUnit Test Framework
/// 
/// Moq kütüphanesi ile mock (sahte) nesneler olu?turulur
/// Mock objects are created using Moq library
/// 
/// FluentAssertions ile test sonuçlar? okunabilir ?ekilde do?rulan?r
/// Test results are verified in readable way using FluentAssertions
/// </summary>
public class TemperatureConverterServiceTests
{
    // Mock logger - Gerçek logger yerine test için kullan?l?r
    // Mock logger - Used for testing instead of real logger
    private readonly Mock<ILogger<TemperatureConverterService>> _mockLogger;

    // Mock mapper - Gerçek mapper yerine test için kullan?l?r
    // Mock mapper - Used for testing instead of real mapper
    private readonly Mock<IMapper> _mockMapper;

    // Test edilecek servis instance'?
    // Service instance to be tested
    private readonly TemperatureConverterService _service;

    /// <summary>
    /// Constructor - Her test metodu çal??madan önce ça?r?l?r
    /// Constructor - Called before each test method runs
    /// 
    /// Test için gerekli mock nesneleri ve servis instance'? olu?turur
    /// Creates necessary mock objects and service instance for testing
    /// </summary>
    public TemperatureConverterServiceTests()
    {
        // Mock logger olu?tur
        // Create mock logger
        _mockLogger = new Mock<ILogger<TemperatureConverterService>>();

        // Mock mapper olu?tur
        // Create mock mapper
        _mockMapper = new Mock<IMapper>();

        // Test edilecek servisi mock ba??ml?l?klarla olu?tur
        // Create service to be tested with mock dependencies
        _service = new TemperatureConverterService(_mockLogger.Object, _mockMapper.Object);
    }

    #region ConvertFahrenheitToCelsius Tests

    /// <summary>
    /// TEST SENARYOSU 1: S?f?r derece Fahrenheit dönü?ümü
    /// TEST SCENARIO 1: Zero degree Fahrenheit conversion
    /// 
    /// Verilen: 0°F
    /// Beklenen: -17.77°C (yakla??k)
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenGivenZeroFahrenheit_ShouldReturnMinusSeventeenPointSevenSevenCelsius()
    {
        // Arrange (Haz?rl?k) - Test verilerini haz?rla
        // Arrange - Prepare test data
        var request = new TemperatureConversionRequestDto { Fahrenheit = 0 };
        var expectedCelsius = -17.77; // (0 - 32) * 5/9 = -17.777...

        // Act (Eylem) - Test edilecek metodu ça??r
        // Act - Call the method to be tested
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert (Do?rulama) - Sonuçlar? do?rula
        // Assert - Verify results
        result.Should().NotBeNull(); // Sonuç null olmamal? / Result should not be null
        result.Fahrenheit.Should().Be(0); // Fahrenheit de?eri 0 olmal? / Fahrenheit value should be 0
        result.Celsius.Should().BeApproximately(expectedCelsius, 0.01); // Celsius ~-17.77 olmal? (0.01 tolerans ile)
        result.ConvertedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1)); // Zaman damgas? ?imdiye yak?n olmal?

        // Logger'?n ça?r?ld???n? do?rula
        // Verify that logger was called
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v != null && v.ToString()!.Contains("conversion requested")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    /// <summary>
    /// TEST SENARYOSU 2: 32°F (suyun donma noktas?) dönü?ümü
    /// TEST SCENARIO 2: 32°F (water freezing point) conversion
    /// 
    /// Verilen: 32°F
    /// Beklenen: 0°C
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenGiven32Fahrenheit_ShouldReturnZeroCelsius()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 32 };

        // Act
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert
        result.Should().NotBeNull();
        result.Fahrenheit.Should().Be(32);
        result.Celsius.Should().Be(0); // (32 - 32) * 5/9 = 0
        result.ConvertedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    /// <summary>
    /// TEST SENARYOSU 3: 212°F (suyun kaynama noktas?) dönü?ümü
    /// TEST SCENARIO 3: 212°F (water boiling point) conversion
    /// 
    /// Verilen: 212°F
    /// Beklenen: 100°C
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenGiven212Fahrenheit_ShouldReturn100Celsius()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 212 };

        // Act
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert
        result.Should().NotBeNull();
        result.Fahrenheit.Should().Be(212);
        result.Celsius.Should().Be(100); // (212 - 32) * 5/9 = 100
    }

    /// <summary>
    /// TEST SENARYOSU 4: Negatif s?cakl?k dönü?ümü
    /// TEST SCENARIO 4: Negative temperature conversion
    /// 
    /// Verilen: -40°F
    /// Beklenen: -40°C (ilginç bir nokta: -40°F = -40°C)
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenGivenNegative40Fahrenheit_ShouldReturnNegative40Celsius()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = -40 };

        // Act
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert
        result.Should().NotBeNull();
        result.Fahrenheit.Should().Be(-40);
        result.Celsius.Should().Be(-40); // (-40 - 32) * 5/9 = -40 (matematiksel bir tesadüf)
    }

    /// <summary>
    /// TEST SENARYOSU 5: Ondal?kl? say? dönü?ümü
    /// TEST SCENARIO 5: Decimal number conversion
    /// 
    /// Verilen: 98.6°F (normal insan vücut s?cakl???)
    /// Beklenen: 37°C (yakla??k)
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenGiven98Point6Fahrenheit_ShouldReturn37Celsius()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 98.6 };
        var expectedCelsius = 37.0; // (98.6 - 32) * 5/9 = 37

        // Act
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert
        result.Should().NotBeNull();
        result.Fahrenheit.Should().Be(98.6);
        result.Celsius.Should().BeApproximately(expectedCelsius, 0.01);
    }

    /// <summary>
    /// TEST SENARYOSU 6: Logger'?n do?ru ça?r?ld???n? do?rulama
    /// TEST SCENARIO 6: Verify logger is called correctly
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_ShouldLogInformationMessages()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 100 };

        // Act
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert - Logger'?n en az 2 kez ça?r?ld???n? do?rula (ba?lang?ç ve sonuç loglar?)
        // Assert - Verify logger was called at least 2 times (start and result logs)
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeast(2));
    }

    /// <summary>
    /// TEST SENARYOSU 7: Çok büyük say? dönü?ümü
    /// TEST SCENARIO 7: Very large number conversion
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenGivenVeryLargeNumber_ShouldReturnCorrectResult()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 1000 };
        var expectedCelsius = 537.77; // (1000 - 32) * 5/9

        // Act
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert
        result.Should().NotBeNull();
        result.Celsius.Should().BeApproximately(expectedCelsius, 0.01);
    }

    /// <summary>
    /// TEST SENARYOSU 8: Theory kullanarak birden fazla test case'i tek seferde test etme
    /// TEST SCENARIO 8: Testing multiple test cases at once using Theory
    /// 
    /// xUnit'in Theory özelli?i ile ayn? test birden fazla veri seti ile çal??t?r?l?r
    /// Using xUnit's Theory feature to run same test with multiple data sets
    /// </summary>
    [Theory]
    [InlineData(0, -17.77)]      // 0°F = -17.77°C
    [InlineData(32, 0)]          // 32°F = 0°C (donma noktas?)
    [InlineData(68, 20)]         // 68°F = 20°C (oda s?cakl???)
    [InlineData(98.6, 37)]       // 98.6°F = 37°C (vücut s?cakl???)
    [InlineData(212, 100)]       // 212°F = 100°C (kaynama noktas?)
    public void ConvertFahrenheitToCelsius_WithMultipleInputs_ShouldReturnExpectedResults(
        double fahrenheit, 
        double expectedCelsius)
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = fahrenheit };

        // Act
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert
        result.Celsius.Should().BeApproximately(expectedCelsius, 0.01);
    }

    #endregion

    #region ConvertFahrenheitToCelsiusAsync Tests

    /// <summary>
    /// TEST SENARYOSU 9: Asenkron metod testi
    /// TEST SCENARIO 9: Async method test
    /// </summary>
    [Fact]
    public async Task ConvertFahrenheitToCelsiusAsync_WhenGiven100Fahrenheit_ShouldReturn37Point78Celsius()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 100 };
        var expectedCelsius = 37.77; // (100 - 32) * 5/9

        // Act
        var result = await _service.ConvertFahrenheitToCelsiusAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Fahrenheit.Should().Be(100);
        result.Celsius.Should().BeApproximately(expectedCelsius, 0.01);
    }

    /// <summary>
    /// TEST SENARYOSU 10: Asenkron metod için Theory testi
    /// TEST SCENARIO 10: Theory test for async method
    /// </summary>
    [Theory]
    [InlineData(50, 10)]
    [InlineData(77, 25)]
    [InlineData(86, 30)]
    public async Task ConvertFahrenheitToCelsiusAsync_WithMultipleInputs_ShouldReturnExpectedResults(
        double fahrenheit,
        double expectedCelsius)
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = fahrenheit };

        // Act
        var result = await _service.ConvertFahrenheitToCelsiusAsync(request);

        // Assert
        result.Celsius.Should().BeApproximately(expectedCelsius, 0.01);
    }

    /// <summary>
    /// TEST SENARYOSU 11: Asenkron metodun gerçekten asenkron çal??t???n? do?rulama
    /// TEST SCENARIO 11: Verify async method actually runs asynchronously
    /// </summary>
    [Fact]
    public async Task ConvertFahrenheitToCelsiusAsync_ShouldCompleteAsynchronously()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 75 };

        // Act
        var task = _service.ConvertFahrenheitToCelsiusAsync(request);
        
        // Task ba?lam?? olmal? ama henüz tamamlanmam?? olabilir
        // Task should have started but might not be completed yet
        task.Should().NotBeNull();

        var result = await task;

        // Assert
        result.Should().NotBeNull();
        task.IsCompleted.Should().BeTrue(); // Task tamamlanm?? olmal?
    }

    #endregion

    #region Edge Cases and Validation Tests

    /// <summary>
    /// TEST SENARYOSU 12: Response DTO'nun tüm alanlar?n?n dolu oldu?unu do?rulama
    /// TEST SCENARIO 12: Verify all fields of response DTO are populated
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_ShouldPopulateAllResponseFields()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 75 };

        // Act
        var result = _service.ConvertFahrenheitToCelsius(request);

        // Assert - Tüm alanlar dolu olmal?
        // Assert - All fields should be populated
        result.Fahrenheit.Should().NotBe(default(double));
        result.Celsius.Should().NotBe(default(double));
        result.ConvertedAt.Should().NotBe(default(DateTime));
        result.ConvertedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    /// <summary>
    /// TEST SENARYOSU 13: Ayn? de?eri iki kez dönü?türdü?ümüzde tutarl? sonuç almal?y?z
    /// TEST SCENARIO 13: Converting same value twice should give consistent results
    /// </summary>
    [Fact]
    public void ConvertFahrenheitToCelsius_WhenCalledTwiceWithSameInput_ShouldReturnConsistentResults()
    {
        // Arrange
        var request = new TemperatureConversionRequestDto { Fahrenheit = 88 };

        // Act
        var result1 = _service.ConvertFahrenheitToCelsius(request);
        var result2 = _service.ConvertFahrenheitToCelsius(request);

        // Assert - Her iki sonuç da ayn? Celsius de?erine sahip olmal?
        // Assert - Both results should have same Celsius value
        result1.Celsius.Should().Be(result2.Celsius);
        result1.Fahrenheit.Should().Be(result2.Fahrenheit);
    }

    #endregion
}
