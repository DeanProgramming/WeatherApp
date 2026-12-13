using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace DeanH_WeatherApp.Models;

public sealed class WeatherData
{
    public required Coordinates Coord { get; init; }
    public required WeatherMeasurements Main { get; init; }
    public required SunTimes Sys { get; init; }
    public required WeatherCondition[] Weather { get; init; }

    [JsonProperty("timezone"), JsonPropertyName("timezone")]
    public int? UtcOffsetSeconds { get; init; }
}

public sealed class WeatherMeasurements
{
    public double Temp { get; init; }
    public double Humidity { get; init; }
}

public sealed class Coordinates
{
    public double Lat { get; init; }
    public double Lon { get; init; }
}

public sealed class WeatherCondition
{
    public required string Description { get; init; }
}

public sealed class SunTimes
{
    public long? Sunrise { get; init; }
    public long? Sunset { get; init; }
}
