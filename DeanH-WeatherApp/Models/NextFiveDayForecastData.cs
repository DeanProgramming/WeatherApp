using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace DeanH_WeatherApp.Models;
 
public sealed class NextFiveDayForecastData
{
    [JsonProperty("cod"), JsonPropertyName("cod")]
    public string? StatusCode { get; init; }

    public int Message { get; init; }

    [JsonProperty("cnt"), JsonPropertyName("cnt")]
    public int ReadingCount { get; init; }

    [JsonProperty("list"), JsonPropertyName("list")]
    public required List<ForecastReading> Readings { get; init; }

    public required ForecastCity City { get; init; }
}

public sealed class ForecastReading
{
    [JsonProperty("dt"), JsonPropertyName("dt")]
    public long Timestamp { get; init; }

    [JsonProperty("main"), JsonPropertyName("main")]
    public required ForecastMeasurements Measurements { get; init; }

    [JsonProperty("weather"), JsonPropertyName("weather")]
    public List<ForecastCondition>? Conditions { get; init; }

    public ForecastClouds? Clouds { get; init; }
    public ForecastWind? Wind { get; init; }
    public int Visibility { get; init; }

    [JsonProperty("pop"), JsonPropertyName("pop")]
    public double PrecipitationProbability { get; init; }

    [JsonProperty("sys"), JsonPropertyName("sys")]
    public ForecastMetadata? Metadata { get; init; }

    [JsonProperty("dt_txt"), JsonPropertyName("dt_txt")]
    public string? TimestampText { get; init; }
}

public sealed class ForecastMeasurements
{
    [JsonProperty("temp"), JsonPropertyName("temp")]
    public double Temperature { get; init; }

    [JsonProperty("feels_like"), JsonPropertyName("feels_like")]
    public double FeelsLike { get; init; }

    [JsonProperty("temp_min"), JsonPropertyName("temp_min")]
    public double MinimumTemperature { get; init; }

    [JsonProperty("temp_max"), JsonPropertyName("temp_max")]
    public double MaximumTemperature { get; init; }

    public int Pressure { get; init; }
    public int Humidity { get; init; }
}

public sealed class ForecastCondition
{
    public int Id { get; init; }

    [JsonProperty("main"), JsonPropertyName("main")]
    public string? Category { get; init; }

    public string? Description { get; init; }
    public string? Icon { get; init; }
}

public sealed class ForecastClouds
{
    [JsonProperty("all"), JsonPropertyName("all")]
    public int CoveragePercent { get; init; }
}

public sealed class ForecastWind
{
    public double Speed { get; init; }

    [JsonProperty("deg"), JsonPropertyName("deg")]
    public int DirectionDegrees { get; init; }

    public double Gust { get; init; }
}

public sealed class ForecastMetadata
{
    [JsonProperty("pod"), JsonPropertyName("pod")]
    public string? PartOfDay { get; init; }
}

public sealed class ForecastCity
{
    public int Id { get; init; }
    public required string Name { get; init; }

    [JsonProperty("coord"), JsonPropertyName("coord")]
    public Coordinates? Coordinates { get; init; }

    public string? Country { get; init; }
    public int Population { get; init; }

    [JsonProperty("timezone", Required = Required.Always), JsonPropertyName("timezone")]
    public int UtcOffsetSeconds { get; init; }

    public long Sunrise { get; init; }
    public long Sunset { get; init; }
}
