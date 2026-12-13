using DeanH_WeatherApp.Models;
using Newtonsoft.Json;
using DeanH_WeatherApp.Options;
using Microsoft.Extensions.Options; 

namespace DeanH_WeatherApp.Services;

public sealed class OpenWeatherClient(HttpClient http, IOptions<OpenWeatherOptions> options)
{
    private readonly string _apiKey = options.Value.ApiKey.Trim();

    public async Task<WeatherData> GetCurrentAsync(string query, CancellationToken token)
    {
        var data = await GetAsync<WeatherData>("weather", query, token);
        if (data.Main is null || data.Sys is null || data.Coord is null ||
            string.IsNullOrWhiteSpace(data.Weather?.FirstOrDefault()?.Description))
            throw new JsonSerializationException("Incomplete current weather response.");

        return data;
    }

    public async Task<NextFiveDayForecastData> GetForecastAsync(string query, CancellationToken token)
    {
        var data = await GetAsync<NextFiveDayForecastData>("forecast", query, token);
        if (data.City is null || data.Readings is null)
            throw new JsonSerializationException("Incomplete forecast response.");

        return data;
    }

    private async Task<T> GetAsync<T>(string endpoint, string query, CancellationToken token) where T : class
    {
        var url = $"{endpoint}?{query}&units=metric&appid={Uri.EscapeDataString(_apiKey)}";
        using var response = await http.GetAsync(url, token);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync(token);
        return JsonConvert.DeserializeObject<T>(body)
            ?? throw new JsonSerializationException("Empty weather response.");
    }
}