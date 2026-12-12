using System.Net;
using DeanH_WeatherApp.Controllers;
using DeanH_WeatherApp.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Moq.Protected;
using Newtonsoft.Json;
using DeanH_WeatherApp.Services;

[TestFixture]
public class NetTestCases
{
    private Mock<HttpMessageHandler> httpMessageHandlerMock = null!;
    private HttpClient httpClient = null!;
    private HomeController controller = null!;

    [SetUp]
    public void Setup()
    {
        httpMessageHandlerMock = new Mock<HttpMessageHandler>();

        httpClient = new HttpClient(httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri("https://api.openweathermap.org/data/2.5/")
        };

        var weatherClient = new OpenWeatherClient(httpClient);
        controller = new HomeController(weatherClient);
    }

    [TearDown]
    public void TearDown()
    {
        controller.Dispose();
        httpClient.Dispose();
    }

    [Test]
    public async Task GetWeatherByLocation_ReturnsCorrectResult()
    {
        // Arrange
        var location = "New York";
        var expectedWeatherData = new WeatherData
        {
            Coord = new Coord { Lat = 1.0, Lon = 2.0 },
            Main = new MainData { Temp = 20.0, Humidity = 50.0 },
            Sys = new Sys { Sunrise = "6:00 AM", Sunset = "6:00 PM" },
            Weather = new[] { new Weather { Description = "Clear sky" } }
        };

        var expectedResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(JsonConvert.SerializeObject(expectedWeatherData))
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await controller.GetWeatherByLocation(location) as JsonResult;

        // Assert
        Assert.IsNotNull(result);

        var actualWeatherData = result.Value as WeatherData;
        Assert.IsNotNull(actualWeatherData);

        Assert.AreEqual(expectedWeatherData.Coord.Lat, actualWeatherData.Coord.Lat);
        Assert.AreEqual(expectedWeatherData.Coord.Lon, actualWeatherData.Coord.Lon);
    }

    [Test]
    public async Task GetWeatherByLocation_HandlesApiError()
    {
        var httpResponseMessage = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.InternalServerError
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        var result = await controller.GetWeatherByLocation("New York");

        Assert.That(result, Is.TypeOf<ObjectResult>());

        var error = (ObjectResult)result;

        Assert.That(error.StatusCode, Is.EqualTo(502));
        Assert.That(error.Value,
            Is.EqualTo("The weather service is unavailable."));
    }

    [Test]
    public async Task GetWeatherByLocation_EmptyInputString()
    {
        var result = await controller.GetWeatherByLocation(" ");

        Assert.That(result, Is.TypeOf<BadRequestObjectResult>());

        var error = (BadRequestObjectResult)result;

        Assert.That(error.StatusCode, Is.EqualTo(400));
        Assert.That(error.Value, Is.EqualTo("Enter a town or valid latitude and longitude."));
    }

    [Test]
    public async Task GetWeatherByLocation_InvalidLocation()
    {
        var httpResponseMessage = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.NotFound
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        var result = await controller.GetWeatherByLocation("InvalidTownXYZ");

        Assert.That(result, Is.TypeOf<NotFoundObjectResult>());

        var error = (NotFoundObjectResult)result;

        Assert.That(error.StatusCode, Is.EqualTo(404));
        Assert.That(error.Value, Is.EqualTo("Location not found."));
    }

    [Test]
    public async Task GetWeatherByLatAndLong_ReturnsCorrectResult()
    {
        var expectedWeatherData = new WeatherData
        {
            Coord = new Coord { Lat = 40.7128, Lon = -74.0060 },
            Main = new MainData { Temp = 20.5, Humidity = 70.0 },
            Sys = new Sys { Sunrise = "6:00 AM", Sunset = "6:00 PM" },
            Weather = new[] { new Weather { Description = "Clear sky" } }
        };


        var httpResponseMessage = new HttpResponseMessage
        {
            Content = new StringContent(JsonConvert.SerializeObject(expectedWeatherData))
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        // Act
        var result = await controller.GetWeatherByLatLong("40.7128", "-74.0060") as JsonResult;

        // Assert
        Assert.IsNotNull(result, "Result should not be null.");

        var weatherData = result.Value as WeatherData;
        Assert.IsNotNull(weatherData, "Weather data should not be null.");
        Assert.AreEqual(expectedWeatherData.Coord.Lat, weatherData.Coord.Lat, "Latitude should match.");
        Assert.AreEqual(expectedWeatherData.Coord.Lon, weatherData.Coord.Lon, "Longitude should match.");


        httpMessageHandlerMock.Protected()
            .Verify<Task<HttpResponseMessage>>("SendAsync",
                Times.Once(),
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("weather")),
                ItExpr.IsAny<CancellationToken>());
    }


    [Test]
    public async Task GetWeatherByLatAndLong_HandlesApiError()
    {
        var httpResponseMessage = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.InternalServerError
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        // Act
        var result = await controller.GetWeatherByLatLong("40.7128", "-74.0060");

        // Assert
        Assert.That(result, Is.TypeOf<ObjectResult>());

        var error = (ObjectResult)result;

        Assert.That(error.StatusCode, Is.EqualTo(502));
        Assert.That(error.Value, Is.EqualTo("The weather service is unavailable."));
    }

    [Test]
    public async Task GetForecastByLocation_ReturnsCorrectResult()
    {
        var expectedForecastData = new NextFiveDayForecastData.Root
        {
            city = new NextFiveDayForecastData.City
            {
                id = 1,
                name = "New York",
                coord = new NextFiveDayForecastData.Coord { lat = 40.7128, lon = -74.0060 },
                country = "TestCountry",
                population = 100000,
                timezone = 3600,
                sunrise = 1609459200,
                sunset = 1609502400
            },
            cod = "200",
            message = 0,
            cnt = 1,
            list = new List<NextFiveDayForecastData.List>
            {
                new NextFiveDayForecastData.List
                {
                    dt = 1609459200,
                    main = new NextFiveDayForecastData.Main
                    {
                        temp = 20.5,
                        feels_like = 19.0,
                        temp_min = 18.0,
                        temp_max = 22.0,
                        pressure = 1012,
                        humidity = 70
                    },
                    weather = new List<NextFiveDayForecastData.Weather>
                    {
                        new NextFiveDayForecastData.Weather
                        {
                            id = 800,
                            main = "Clear",
                            description = "Clear sky",
                            icon = "01d"
                        }
                    },
                    clouds = new NextFiveDayForecastData.Clouds { all = 0 },
                    wind = new NextFiveDayForecastData.Wind
                    {
                        speed = 3.0,
                        deg = 150,
                        gust = 5.0
                    },
                    visibility = 10000,
                    pop = 0.1,
                    sys = new NextFiveDayForecastData.Sys { pod = "d" },
                    dt_txt = "2022-01-01 12:00:00"
                }
            }
        };

        var httpResponseMessage = new HttpResponseMessage
        {
            Content = new StringContent(JsonConvert.SerializeObject(expectedForecastData))
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        // Act
        var result = await controller.Get5DayForecastByLocation("New York");

        // Assert
        Assert.That(result, Is.TypeOf<JsonResult>());
        var jsonResult = (JsonResult)result;
        Assert.That(jsonResult.Value, Is.TypeOf<NextFiveDayForecastData.Root>());

        var forecastData = (NextFiveDayForecastData.Root)jsonResult.Value!;
        Assert.That(forecastData.city.name, Is.EqualTo(expectedForecastData.city.name));
        Assert.That(forecastData.list, Has.Count.EqualTo(expectedForecastData.cnt));
        Assert.That(forecastData.list[0].main.temp, Is.EqualTo(expectedForecastData.list[0].main.temp));

        httpMessageHandlerMock.Protected()
            .Verify<Task<HttpResponseMessage>>("SendAsync",
                Times.Once(),
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.AbsolutePath == "/data/2.5/forecast"),
                ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task GetForecastByLocation_HandlesApiError()
    {
        var httpResponseMessage = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.InternalServerError
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        // Act
        var result = await controller.Get5DayForecastByLocation("New York");

        // Assert
        Assert.That(result, Is.TypeOf<ObjectResult>());

        var error = (ObjectResult)result;

        Assert.That(error.StatusCode, Is.EqualTo(502));
        Assert.That(error.Value, Is.EqualTo("The weather service is unavailable."));
    }

    [Test]
    public async Task GetForecastByLatAndLong_ReturnsCorrectResult()
    {
        var expectedForecastData = new NextFiveDayForecastData.Root
        {
            city = new NextFiveDayForecastData.City
            {
                id = 1,
                name = "New York",
                coord = new NextFiveDayForecastData.Coord { lat = 40.7128, lon = -74.0060 },
                country = "TestCountry",
                population = 100000,
                timezone = 3600,
                sunrise = 1609459200,
                sunset = 1609502400
            },
            cod = "200",
            message = 0,
            cnt = 1,
            list = new List<NextFiveDayForecastData.List>
            {
                new NextFiveDayForecastData.List
                {
                    dt = 1609459200,
                    main = new NextFiveDayForecastData.Main
                    {
                        temp = 20.5,
                        feels_like = 19.0,
                        temp_min = 18.0,
                        temp_max = 22.0,
                        pressure = 1012,
                        humidity = 70
                    },
                    weather = new List<NextFiveDayForecastData.Weather>
                    {
                        new NextFiveDayForecastData.Weather
                        {
                            id = 800,
                            main = "Clear",
                            description = "Clear sky",
                            icon = "01d"
                        }
                    },
                    clouds = new NextFiveDayForecastData.Clouds { all = 0 },
                    wind = new NextFiveDayForecastData.Wind
                    {
                        speed = 3.0,
                        deg = 150,
                        gust = 5.0
                    },
                    visibility = 10000,
                    pop = 0.1,
                    sys = new NextFiveDayForecastData.Sys { pod = "d" },
                    dt_txt = "2022-01-01 12:00:00"
                }
            }
        };

        var httpResponseMessage = new HttpResponseMessage
        {
            Content = new StringContent(JsonConvert.SerializeObject(expectedForecastData))
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        // Act
        var result = await controller.Get5DayForecastByLatLong("40.7128", "-74.0060");

        // Assert
        Assert.That(result, Is.TypeOf<JsonResult>());
        var jsonResult = (JsonResult)result;
        Assert.That(jsonResult.Value, Is.TypeOf<NextFiveDayForecastData.Root>());

        var forecastData = (NextFiveDayForecastData.Root)jsonResult.Value!;
        Assert.That(forecastData.city.name, Is.EqualTo(expectedForecastData.city.name));
        Assert.That(forecastData.list, Has.Count.EqualTo(expectedForecastData.cnt));
        Assert.That(forecastData.list[0].main.temp, Is.EqualTo(expectedForecastData.list[0].main.temp));

        httpMessageHandlerMock.Protected()
            .Verify<Task<HttpResponseMessage>>("SendAsync",
                Times.Once(),
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.AbsolutePath == "/data/2.5/forecast"),
                ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task GetForecastByLatAndLong_HandlesApiError()
    {
        var httpResponseMessage = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.InternalServerError
        };

        httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        // Act
        var result = await controller.Get5DayForecastByLatLong("40.7128", "-74.0060");

        // Assert
        Assert.That(result, Is.TypeOf<ObjectResult>());

        var error = (ObjectResult)result;

        Assert.That(error.StatusCode, Is.EqualTo(502));
        Assert.That(error.Value, Is.EqualTo("The weather service is unavailable."));
    }
}
