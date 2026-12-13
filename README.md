# Live Weather & Map

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/en-us/download/dotnet/9.0)
[![NUnit](https://img.shields.io/badge/Tests-NUnit-22B455?logo=dotnet)](https://nunit.org/)
[![Azure App Service](https://img.shields.io/badge/Hosted_on-Azure_App_Service-0078D4?logo=microsoftazure)](https://weatherapp-deanholland.azurewebsites.net/)

**Live Weather & Map** is an ASP.NET Core MVC weather dashboard that combines current conditions, multi-day forecast analysis, and interactive mapping in one responsive interface.

Users can search for a place manually or allow browser location access. The application retrieves live data from OpenWeatherMap through server-side controller actions, groups three-hour forecast readings into daily summaries, and centres an OpenStreetMap view on the selected coordinates.

## Live Demo

**[Open Live Weather & Map](https://weatherapp-deanholland.azurewebsites.net/)**

The Azure App Service may take up to a minute to wake after a period of inactivity. Browser location permission is optional; enter a town or city to search manually instead.

## Overview

The project demonstrates a complete external-API workflow across an ASP.NET Core MVC back end and a JavaScript front end. The browser requests weather data from the application's controller endpoints, the controller uses a typed `OpenWeatherClient` to call OpenWeatherMap asynchronously, and the returned coordinates are used to refresh an embedded OpenStreetMap.

Forecast processing happens in the browser. Three-hour readings are grouped by date and converted into concise daily average, highest, and lowest temperature summaries.

## Features

### Location lookup

- Search for weather by town, city, or another OpenWeatherMap-supported location
- Use browser geolocation to load weather for the user's current coordinates
- Fall back to manual search when location permission is unavailable or declined
- Display clear feedback for empty or invalid searches

### Current conditions

- Current temperature in degrees Celsius
- Humidity percentage
- Human-readable weather description
- Sunrise and sunset times in the selected location's local time

### Forecast analysis

- Retrieve OpenWeatherMap's five-day, three-hour forecast data
- Group individual forecast readings into daily summaries
- Calculate the average, highest, and lowest temperature for each displayed day
- Cancel pending requests and replace previous results when the user searches for another location

### Interactive map

- Centre an OpenStreetMap embed on the coordinates returned with the weather data
- Refresh the surrounding map whenever the selected location changes
- Keep weather information and geographical context together on one page

### Responsive interface

- Responsive search controls for desktop and mobile widths
- Flexible forecast cards that wrap as the available space changes
- Bootstrap layout components with focused custom CSS and JavaScript

## Core Workflows

### 1. Search by location

The user enters a location. JavaScript URL-encodes the value and requests current weather and forecast data from the MVC controller. `OpenWeatherClient` queries OpenWeatherMap and validates the JSON response. The controller returns the relevant data to the browser for rendering.

### 2. Use the current position

If the user grants browser location permission, the application sends the supplied latitude and longitude to dedicated controller actions. The same coordinates determine the centre of the OpenStreetMap view.

### 3. Summarise the forecast

The browser groups readings by local date using the location's UTC offset. Each card shows the average, high, and low temperatures for a complete day of eight readings spaced three hours apart. Partial days are skipped, so a five-day forecast can show fewer than five cards.

## System Architecture

```mermaid
flowchart TD
    UI["Razor view and JavaScript"] --> Web["ASP.NET Core MVC controller"]
    Web <--> Client["OpenWeatherClient"]
    Client <--> Weather["OpenWeatherMap REST APIs"]
    Web --> UI
    UI --> Map["OpenStreetMap embed"]
```

The application separates responsibilities across three main areas:

1. **Presentation layer**
   - Razor views, Bootstrap, and responsive CSS
   - Browser geolocation, API requests, forecast aggregation, and DOM updates in JavaScript

2. **Application layer**
   - MVC routes for location-based and coordinate-based requests
   - Input validation, request cancellation, and error handling

3. **External-service integration**
   - Typed `OpenWeatherClient` with a 10-second timeout and response validation
   - OpenWeatherMap current-weather and five-day forecast endpoints
   - OpenStreetMap's embeddable map view

## External Services

| Service | Responsibility |
| --- | --- |
| OpenWeatherMap Current Weather API | Returns live conditions and coordinates for a location |
| OpenWeatherMap 5 Day / 3 Hour Forecast API | Supplies forecast readings used to calculate daily summaries |
| OpenStreetMap | Displays an interactive map centred on the resolved coordinates |
| Browser Geolocation API | Optionally supplies the user's latitude and longitude |

## Technology Stack

| Area | Technology |
| --- | --- |
| Web application | .NET 9, ASP.NET Core MVC, Razor Views |
| External data | OpenWeatherMap REST APIs |
| Mapping | OpenStreetMap embedded map |
| HTTP and JSON | `IHttpClientFactory`, `HttpClient`, Newtonsoft.Json |
| Front end | HTML, CSS, JavaScript, Bootstrap |
| Testing | NUnit, Moq, mocked `HttpMessageHandler`, Coverlet, Node.js test runner |
| Delivery | GitHub Actions build/test/publish workflow and Azure App Service |

## Automated Tests

The NUnit tests cover the server-side weather integration without making live external API calls. Moq supplies a controlled `HttpMessageHandler`, allowing success and failure paths to be tested deterministically.

Coverage includes:

- current-weather lookup by location
- current-weather lookup by latitude and longitude
- five-day forecast lookup by location
- five-day forecast lookup by latitude and longitude
- unsuccessful upstream API responses
- invalid locations and coordinates, timeouts, and malformed or incomplete responses

The JavaScript tests cover local dates, complete forecast days, card rendering, and sunrise and sunset times.

Run both suites from the repository root with

```bash
dotnet test --configuration Release
node --test WeatherAppTestProject/DailyForecast.test.js
```

The repository also contains a GitHub Actions workflow that restores, builds, runs the NUnit tests, publishes the web project, and uploads the published output as an artifact for pushes and pull requests targeting `main`.

## Running the Project Locally

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/9.0)
- [Node.js](https://nodejs.org/) for the JavaScript tests only
- A free [OpenWeatherMap API key](https://openweathermap.org/api)

### 1. Clone and restore

```bash
git clone --branch develop https://github.com/DeanProgramming/WeatherApp.git
cd WeatherApp
dotnet restore
```

### 2. Configure the API key

For local development, store your OpenWeatherMap API key with .NET User Secrets from the repository root.

```bash
dotnet user-secrets set "OpenWeather:ApiKey" "YOUR_OPENWEATHERMAP_API_KEY" --project DeanH-WeatherApp/DeanH-WeatherApp.csproj
```

Replace `YOUR_OPENWEATHERMAP_API_KEY` with your own key. For Azure App Service, set the `OpenWeather__ApiKey` environment variable. The application will not start if the key is missing, blank, or set to `API_KEY`.

### 3. Run the application

```bash
dotnet run --project DeanH-WeatherApp/DeanH-WeatherApp.csproj
```

Open the HTTPS address printed by ASP.NET Core in the terminal.

## Configuration

| Setting | Purpose | Required |
| --- | --- | --- |
| `OpenWeather:ApiKey` | Authenticates requests to OpenWeatherMap | Yes |
| Browser location permission | Enables automatic coordinate-based lookup | No |

Weather requests use metric units, so temperatures are returned and displayed in degrees Celsius.

## Project Structure

| Path | Contents |
| --- | --- |
| `DeanH-WeatherApp/Controllers` | MVC actions, input validation, and error handling |
| `DeanH-WeatherApp/Services` | Typed OpenWeatherMap client |
| `DeanH-WeatherApp/Options` | OpenWeatherMap configuration |
| `DeanH-WeatherApp/Models` | Current-weather and forecast response models |
| `DeanH-WeatherApp/Views` | Razor pages and shared layout |
| `DeanH-WeatherApp/wwwroot/js` | Geolocation, fetching, forecast analysis, and UI rendering |
| `DeanH-WeatherApp/wwwroot/css` | Responsive application styling |
| `WeatherAppTestProject` | NUnit and Moq tests and JavaScript forecast tests |
| `.github/workflows` | Automated restore, build, test, publish, and artifact workflow |

## Design Documentation

The original project design, component breakdown, and architectural decisions are documented in the **[Live Weather and Map Application Design Document](https://deanprogramming.github.io/CV/Live%20Weather%20and%20Map%20Application%20Design%20Doc.pdf)**.

## API and Data Notes

- Weather and forecast values depend on OpenWeatherMap availability, coverage, and API limits.
- OpenStreetMap is loaded as an external embedded map after a location is resolved.
- Location permission is handled by the browser and is not required for manual searches.
- The application does not create user accounts or persist searched locations.
- Sunrise, sunset, and forecast dates use the UTC offset supplied by OpenWeatherMap. Missing sun times or offsets are shown as `Unavailable` for sunrise and sunset.

## Author

Built by **Dean Holland** as a personal software-development portfolio project.

GitHub: [DeanProgramming](https://github.com/DeanProgramming)
