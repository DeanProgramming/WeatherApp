using System.Globalization;
using System.Net;
using DeanH_WeatherApp.Models;
using DeanH_WeatherApp.Services;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace DeanH_WeatherApp.Controllers;

public class HomeController(OpenWeatherClient client) : Controller
{
    public IActionResult Index() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public ViewResult Error()
    {
        var result = View(nameof(Error), new ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier
        });

        result.StatusCode = StatusCodes.Status500InternalServerError;
        return result;
    }

    public Task<IActionResult> GetWeatherByLocation(string? location, CancellationToken token = default) =>
        Search<WeatherData>(TownQuery(location), client.GetCurrentAsync, token);

    public Task<IActionResult> GetWeatherByLatLong(string? lat, string? lon, CancellationToken token = default) =>
        Search<WeatherData>(CoordinateQuery(lat, lon), client.GetCurrentAsync, token);

    public Task<IActionResult> Get5DayForecastByLocation(string? location, CancellationToken token = default) =>
        Search<NextFiveDayForecastData.Root>(TownQuery(location), client.GetForecastAsync, token);

    public Task<IActionResult> Get5DayForecastByLatLong(string? lat, string? lon, CancellationToken token = default) =>
        Search<NextFiveDayForecastData.Root>(CoordinateQuery(lat, lon), client.GetForecastAsync, token);

    private static string? TownQuery(string? location) =>
        string.IsNullOrWhiteSpace(location) ? null : $"q={Uri.EscapeDataString(location.Trim())}";

    private static string? CoordinateQuery(string? lat, string? lon)
    {
        static bool Valid(string? value, int limit, out double number) =>
            double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
            && Math.Abs(number) <= limit;

        if (!Valid(lat, 90, out var latitude) || !Valid(lon, 180, out var longitude))
            return null;

        return FormattableString.Invariant($"lat={latitude}&lon={longitude}");
    }

    private async Task<IActionResult> Search<T>(string? query,
        Func<string, CancellationToken, Task<T>> fetch, CancellationToken token)
    {
        if (query is null)
            return BadRequest("Enter a town or valid latitude and longitude.");

        try
        {
            return Json(await fetch(query, token));
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound("Location not found.");
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return StatusCode(504, "The weather service timed out.");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return StatusCode(502, "The weather service is unavailable.");
        }
    }
}
