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
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

[TestFixture]
public class NetTestCases
{
    private const string InvalidInput = "Enter a town or valid latitude and longitude.";
    private const string ServiceUnavailable = "The weather service is unavailable.";

    private const string WeatherJson = """
        {
          "coord": { "lat": 50.8225, "lon": -0.1372 },
          "main": { "temp": 12.5, "humidity": 76 },
          "timezone": 3600,
          "sys": { "sunrise": 1780285800, "sunset": 1780344300 },
          "weather": [{ "description": "light rain" }]
        }
        """;

    private const string ForecastJson = """
        {
          "cod": "200",
          "cnt": 2,
          "city": { "name": "New York", "timezone": -18000 },
          "list": [
            {
              "dt": 1735711200,
              "dt_txt": "2025-01-01 06:00:00",
              "main": { "temp": -2.5, "feels_like": -6, "temp_min": -3, "temp_max": -2 },
              "weather": [{ "main": "Snow", "description": "light snow" }],
              "wind": { "deg": 280 },
              "clouds": { "all": 90 },
              "pop": 0.75,
              "sys": { "pod": "n" }
            },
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
    public void Error_Returns500WithRequestIdWithoutCallingOpenWeather()
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { TraceIdentifier = "test-request" }
        };
        _controller.TempData = Mock.Of<ITempDataDictionary>();

        var result = _controller.Error();

        Assert.That(result.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
        Assert.That(result.ViewName, Is.EqualTo("Error"));
        Assert.That(result.Model, Is.TypeOf<ErrorViewModel>());
        Assert.That(((ErrorViewModel)result.Model!).RequestId, Is.EqualTo("test-request"));
        _handler.VerifyNoOtherCalls();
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
    public async Task CurrentWeather_PreservesBrowserFieldsAndNumericSunTimes()
    {
        RespondWith(HttpStatusCode.OK, WeatherJson);

        var data = ReadJson<WeatherData>(await _controller.GetWeatherByLocation("Brighton"));
        var json = JsonSerializer.SerializeToElement(data, JsonSerializerOptions.Web);

        Assert.That(json.GetProperty("timezone").GetInt32(), Is.EqualTo(3600));
        Assert.That(json.GetProperty("sys").GetProperty("sunrise").GetInt64(), Is.EqualTo(1780285800L));
        Assert.That(json.GetProperty("sys").GetProperty("sunset").GetInt64(), Is.EqualTo(1780344300L));
        Assert.That(json.GetProperty("main").GetProperty("temp").GetDouble(), Is.EqualTo(12.5));
        Assert.That(json.GetProperty("coord").GetProperty("lat").GetDouble(), Is.EqualTo(50.8225));
        Assert.That(json.GetProperty("weather")[0].GetProperty("description").GetString(),
            Is.EqualTo("light rain"));
    }

    [Test]
    public async Task CurrentWeather_MissingOffsetDoesNotDefaultToUtc()
    {
        const string json = """
            {
              "coord": { "lat": 50.82, "lon": -0.14 },
              "main": { "temp": 12, "humidity": 75 },
              "sys": { "sunrise": 1780285800, "sunset": 1780344300 },
              "weather": [{ "description": "clear sky" }]
            }
            """;
        RespondWith(HttpStatusCode.OK, json);

        var data = ReadJson<WeatherData>(await _controller.GetWeatherByLocation("Brighton"));

        Assert.That(data.UtcOffsetSeconds, Is.Null);
        Assert.That(data.Main.Temp, Is.EqualTo(12));
    }

    [Test]
    public async Task Forecast_MapsOpenWeatherFieldsAndPreservesBrowserNames()
    {
        RespondWith(HttpStatusCode.OK, ForecastJson);

        var result = await _controller.Get5DayForecastByLocation("New York");
        var forecast = ReadJson<NextFiveDayForecastData>(result);
        var first = forecast.Readings[0];

        Assert.That(first.Timestamp, Is.EqualTo(1735711200L));
        Assert.That(first.TimestampText, Is.EqualTo("2025-01-01 06:00:00"));
        Assert.That(first.Measurements.FeelsLike, Is.EqualTo(-6));
        Assert.That(first.Measurements.MinimumTemperature, Is.EqualTo(-3));
        Assert.That(first.Measurements.MaximumTemperature, Is.EqualTo(-2));
        Assert.That(first.Conditions?[0].Category, Is.EqualTo("Snow"));
        Assert.That(first.Wind?.DirectionDegrees, Is.EqualTo(280));
        Assert.That(first.Clouds?.CoveragePercent, Is.EqualTo(90));
        Assert.That(first.PrecipitationProbability, Is.EqualTo(0.75));
        Assert.That(first.Metadata?.PartOfDay, Is.EqualTo("n"));

        var json = JsonSerializer.SerializeToElement(forecast, JsonSerializerOptions.Web);
        var reading = json.GetProperty("list")[0];

        Assert.That(json.GetProperty("city").GetProperty("timezone").GetInt32(), Is.EqualTo(-18000));
        Assert.That(reading.GetProperty("dt").GetInt64(), Is.EqualTo(1735711200L));
        Assert.That(reading.GetProperty("main").GetProperty("temp").GetDouble(), Is.EqualTo(-2.5));
        Assert.That(reading.GetProperty("main").GetProperty("feels_like").GetDouble(), Is.EqualTo(-6));
        Assert.That(reading.GetProperty("dt_txt").GetString(), Is.EqualTo(first.TimestampText));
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

    [TestCase("""{"city":{"name":"New York","timezone":-18000}}""")]
    [TestCase("""{"city":{"name":"New York"},"list":[]}""")]
    public async Task GetForecastByLocation_IncompleteForecastWithStatus200_Returns502(string json)
    {
        RespondWith(HttpStatusCode.OK, json);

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
        Assert.That(data.UtcOffsetSeconds, Is.EqualTo(3600));
        Assert.That(data.Sys.Sunrise, Is.EqualTo(1780285800L));
        Assert.That(data.Sys.Sunset, Is.EqualTo(1780344300L));
    }

    private static void AssertForecast(IActionResult result)
    {
        var forecast = ReadJson<NextFiveDayForecastData>(result);
        Assert.That(forecast.StatusCode, Is.EqualTo("200"));
        Assert.That(forecast.City.Name, Is.EqualTo("New York"));
        Assert.That(forecast.City.UtcOffsetSeconds, Is.EqualTo(-18000));
        Assert.That(forecast.Readings, Has.Count.EqualTo(2));
        Assert.That(forecast.ReadingCount, Is.EqualTo(forecast.Readings.Count));
        Assert.That(forecast.Readings.Select(row => row.Measurements.Temperature),
            Is.EqualTo(new[] { -2.5, 1.5 }));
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