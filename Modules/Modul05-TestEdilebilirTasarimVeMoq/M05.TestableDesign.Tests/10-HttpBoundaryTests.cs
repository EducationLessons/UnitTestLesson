using System.Net;
using FluentAssertions;
using M05.TestableDesign.Ports;
using M05.TestableDesign.Tests.Doubles;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 11 — HttpClient'ı doğru sınırda taklit etmek.
///
/// Dikkat edin: HttpClient mock'lanmadı. Onun yerine SAHTE BİR HANDLER'lı
/// gerçek bir HttpClient kullanıyoruz. Böylece serileştirme, URI kurulumu,
/// durum kodu işleme gibi GERÇEK davranışlar test kapsamında kalıyor.
/// </summary>
public class HttpBoundaryTests
{
    private const string SuccessJson = """{"city":"Ankara","temperatureCelsius":21.5}""";

    [Fact]
    public async Task GetAsync_DeserializesSuccessfulResponse()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, SuccessJson);
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://hava.ornek/") };
        var sut = new WeatherClient(httpClient);

        var snapshot = await sut.GetAsync("Ankara");

        snapshot.City.Should().Be("Ankara");
        snapshot.TemperatureCelsius.Should().Be(21.5m);
    }

    [Fact]
    public async Task GetAsync_BuildsExpectedRequestUri()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, SuccessJson);
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://hava.ornek/") };
        var sut = new WeatherClient(httpClient);

        await sut.GetAsync("İzmir Konak");

        // URI kurulumu ve kaçış (escaping) da davranışın parçasıdır:
        // burada boşluğun ve Türkçe karakterin doğru kodlandığını doğruluyoruz.
        var request = handler.Requests.Should().ContainSingle().Subject;
        // DİKKAT: Uri.ToString() kaçış karakterlerini ÇÖZER (decode eder).
        // Kodlamanın doğruluğunu görmek için AbsoluteUri kullanın.
        request.RequestUri!.AbsoluteUri.Should().Be("https://hava.ornek/weather?city=%C4%B0zmir%20Konak");
        request.Method.Should().Be(HttpMethod.Get);
    }

    [Fact]
    public async Task GetAsync_WhenServerReturns500_Throws()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.InternalServerError, "{}");
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://hava.ornek/") };
        var sut = new WeatherClient(httpClient);

        var act = () => sut.GetAsync("Ankara");

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task GetAsync_WhenHandlerFaults_PropagatesNetworkFailure()
    {
        // Ağ hatası enjeksiyonu: gerçek sınır bunu yapabilir, o hâlde test edebiliriz.
        var handler = new StubHttpMessageHandler(_ => throw new HttpRequestException("Bağlantı koptu"));
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://hava.ornek/") };
        var sut = new WeatherClient(httpClient);

        var act = () => sut.GetAsync("Ankara");

        await act.Should().ThrowAsync<HttpRequestException>().WithMessage("Bağlantı koptu");
    }
}
