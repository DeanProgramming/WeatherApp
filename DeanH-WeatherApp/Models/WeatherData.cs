namespace DeanH_WeatherApp.Models
{
    public class WeatherData
    {
        public required Coord Coord { get; set; }
        public required MainData Main { get; set; }
        public required Sys Sys { get; set; }
        public required Weather[] Weather { get; set; }
    }

    public class MainData
    {
        public double Temp { get; set; } 
        public double Humidity { get; set; }
    }

    public class Coord
    {
        public double Lat { get; set; }
        public double Lon { get; set; }
    }

    public class Weather
    {
        public required string Description { get; set; }
    }

    public class Sys
    {
        public required string Sunrise { get; set; }
        public required string Sunset { get; set; }
    }
}
