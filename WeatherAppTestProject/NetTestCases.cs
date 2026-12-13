using System.Net;
using System.Text;
using DeanH_WeatherApp.Controllers;
using DeanH_WeatherApp.Models;
using DeanH_WeatherApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Moq;
using Moq.Protected;
using DeanH_WeatherApp.Options;
using Microsoft.Extensions.Options;

[TestFixture]
public class NetTestCases
{
    private const string InvalidInput = "Enter a town or valid latitude and longitude.";
    private const string ServiceUnavailable = "The weather service is unavailable.";

    private const string WeatherJson = """
        {
          "coord": { "lat": 50.8225, "lon": -0.1372 },
          "main": { "temp": 12.5, "humidity": 76 },
          "sys": { "sunrise": 1735718400, "sunset": 1735747200 },
          "weather": [{ "description": "light rain" }]
        }
        """;

    private const string ForecastJson = """
        {
          "cod": "200",
          "cnt": 2,
          "city": { "name": "New York", "timezone": -18000 },
          "list": [
            { "dt": 1735711200, "main": { "temp": -2.5 } },
            { "dt": 1735722000, "main": { "temp": 1.5 } }
          ]
        }
        """;

    private Mock<HttpMessageHandler> _handler = null!;
    private HttpClient _http = null!;
    private HomeController _controller = null!;
    private Uri? _requestUri;
    private const string TestApiKey = "test-api-key";

    [SetUp]
    public void Setup()
    {
        _requestUri = null;
        _handler = new Mock<HttpMessageHandler>();
        _http = new HttpClient(_handler.Object)
        {
            BaseAddress = new Uri("https://api.openweathermap.org/data/2.5/")
        };
        
        var options = Options.Create(new OpenWeatherOptions
        {
            ApiKey = TestApiKey
        });

        _controller = new HomeController(new OpenWeatherClient(_http, options));
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
        _http.Dispose();
    }

    [Test]
    public async Task GetWeatherByLocation_ReturnsCorrectResult()
    {
        RespondWith(HttpStatusCode.OK, WeatherJson);

        var result = await _controller.GetWeatherByLocation("  Brighton & Hove  ");

        AssertWeather(result);
        VerifyGet("weather", ("q", "Brighton & Hove"));
    }

    [Test]
    public async Task GetWeatherByLatAndLong_ReturnsCorrectResult()
    {
        RespondWith(HttpStatusCode.OK, WeatherJson);

        var result = await _controller.GetWeatherByLatLong("50.8225", "-0.1372");

        AssertWeather(result);
        VerifyGet("weather", ("lat", "50.8225"), ("lon", "-0.1372"));
    }

    [Test]
    public async Task GetForecastByLocation_ReturnsCorrectResult()
    {
        RespondWith(HttpStatusCode.OK, ForecastJson);

        var result = await _controller.Get5DayForecastByLocation("New York");

        AssertForecast(result);
        VerifyGet("forecast", ("q", "New York"));
    }

    [Test]
    public async Task GetForecastByLatAndLong_ReturnsCorrectResult()
    {
        RespondWith(HttpStatusCode.OK, ForecastJson);

        var result = await _controller.Get5DayForecastByLatLong("40.7128", "-74.0060");

        AssertForecast(result);
        VerifyGet("forecast", ("lat", "40.7128"), ("lon", "-74.006"));
    }

    [Test]
    public async Task GetWeatherByLocation_EmptyInputString()
    {
        var result = await _controller.GetWeatherByLocation("   ");

        AssertError<BadRequestObjectResult>(result, 400, InvalidInput);
        _handler.VerifyNoOtherCalls();
    }

    [TestCase("90.0001", "0")]
    [TestCase("0", "-180.0001")]
    [TestCase("north", "10")]
    [TestCase("53.65", null)]
    public async Task GetWeatherByLatLong_InvalidCoordinates_Returns400WithoutCallingApi(
        string? latitude, string? longitude)
    {
        var result = await _controller.GetWeatherByLatLong(latitude, longitude);

        AssertError<BadRequestObjectResult>(result, 400, InvalidInput);
        _handler.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetWeatherByLocation_InvalidLocation()
    {
        RespondWith(HttpStatusCode.NotFound);

        var result = await _controller.GetWeatherByLocation("InvalidTownXYZ");

        AssertError<NotFoundObjectResult>(result, 404, "Location not found.");
        VerifyGet("weather", ("q", "InvalidTownXYZ"));
    }

    [Test]
    public async Task GetWeatherByLocation_HandlesApiError()
    {
        RespondWith(HttpStatusCode.InternalServerError);

        var result = await _controller.GetWeatherByLocation("Huddersfield");

        AssertError<ObjectResult>(result, 502, ServiceUnavailable);
    }

    [Test]
    public async Task GetWeatherByLatAndLong_HandlesApiError()
    {
        RespondWith(HttpStatusCode.InternalServerError);

        var result = await _controller.GetWeatherByLatLong("50.8225", "-0.1372");

        AssertError<ObjectResult>(result, 502, ServiceUnavailable);
    }

    [Test]
    public async Task GetForecastByLocation_HandlesApiError()
    {
        RespondWith(HttpStatusCode.InternalServerError);

        var result = await _controller.Get5DayForecastByLocation("New York");

        AssertError<ObjectResult>(result, 502, ServiceUnavailable);
    }

    [Test]
    public async Task GetForecastByLatAndLong_HandlesApiError()
    {
        RespondWith(HttpStatusCode.InternalServerError);

        var result = await _controller.Get5DayForecastByLatLong("40.7128", "-74.0060");

        AssertError<ObjectResult>(result, 502, ServiceUnavailable);
    }

    [Test]
    public async Task GetWeatherByLocation_UpstreamTimeout_Returns504()
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new TaskCanceledException("Upstream timeout"));

        var result = await _controller.GetWeatherByLocation("Huddersfield", CancellationToken.None);

        AssertError<ObjectResult>(result, 504, "The weather service timed out.");
    }

    [Test]
    public async Task GetWeatherByLocation_MalformedJsonWithStatus200_Returns502()
    {
        RespondWith(HttpStatusCode.OK, "{ invalid json }");

        var result = await _controller.GetWeatherByLocation("Huddersfield");

        AssertError<ObjectResult>(result, 502, ServiceUnavailable);
    }

    [Test]
    public async Task GetForecastByLocation_MissingReadingsWithStatus200_Returns502()
    {
        RespondWith(HttpStatusCode.OK, """{"city":{"name":"New York","timezone":-18000}}""");

        var result = await _controller.Get5DayForecastByLocation("New York");

        AssertError<ObjectResult>(result, 502, ServiceUnavailable);
    }

    private void RespondWith(HttpStatusCode status, string json = "{}")
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((request, _) =>
            {
                _requestUri = request.RequestUri;
            })
            .ReturnsAsync(() => new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
    }

    private void VerifyGet(string endpoint, params (string Name, string Value)[] parameters)
    {
        _handler.Protected().Verify<Task<HttpResponseMessage>>(
            "SendAsync", Times.Once(),
            ItExpr.Is<HttpRequestMessage>(request => request.Method == HttpMethod.Get),
            ItExpr.IsAny<CancellationToken>());
        _handler.VerifyNoOtherCalls();

        Assert.That(_requestUri, Is.Not.Null);
        Assert.That(_requestUri!.AbsolutePath, Is.EqualTo($"/data/2.5/{endpoint}"));
        var query = QueryHelpers.ParseQuery(_requestUri.Query);
        Assert.That(query["units"].ToString(), Is.EqualTo("metric"));
        Assert.That(query["appid"].ToString(), Is.EqualTo(TestApiKey));
        foreach (var (name, expected) in parameters)
        {
            Assert.That(query[name].ToString(), Is.EqualTo(expected), $"Query parameter '{name}'");
        }
    }

    private static T ReadJson<T>(IActionResult result) where T : class
    {
        Assert.That(result, Is.TypeOf<JsonResult>());
        var value = ((JsonResult)result).Value;
        Assert.That(value, Is.TypeOf<T>());
        return (T)value!;
    }

    private static void AssertWeather(IActionResult result)
    {
        var data = ReadJson<WeatherData>(result);
        Assert.That(data.Coord.Lat, Is.EqualTo(50.8225).Within(0.000001));
        Assert.That(data.Coord.Lon, Is.EqualTo(-0.1372).Within(0.000001));
        Assert.That(data.Main.Temp, Is.EqualTo(12.5));
        Assert.That(data.Main.Humidity, Is.EqualTo(76.0));
        Assert.That(data.Weather[0].Description, Is.EqualTo("light rain"));
    }

    private static void AssertForecast(IActionResult result)
    {
        var forecast = ReadJson<NextFiveDayForecastData.Root>(result);
        Assert.That(forecast.city.name, Is.EqualTo("New York"));
        Assert.That(forecast.city.timezone, Is.EqualTo(-18000));
        Assert.That(forecast.list, Has.Count.EqualTo(2));
        Assert.That(forecast.cnt, Is.EqualTo(forecast.list.Count));
        Assert.That(forecast.list.Select(row => row.main.temp), Is.EqualTo(new[] { -2.5, 1.5 }));
    }

    private static void AssertError<T>(IActionResult result, int status, string message)
        where T : ObjectResult
    {
        Assert.That(result, Is.TypeOf<T>());
        var error = (ObjectResult)result;
        Assert.That(error.StatusCode, Is.EqualTo(status));
        Assert.That(error.Value, Is.EqualTo(message));
    }
}
