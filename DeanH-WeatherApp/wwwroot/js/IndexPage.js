function refreshMap(latitude, longitude) {
    var iframe = document.getElementById('mapIframe');
    var src = `https://www.openstreetmap.org/export/embed.html?bbox=${longitude - 0.008}%2C${latitude - 0.005}%2C${longitude + 0.008}%2C${latitude + 0.005}&amp;layer=mapnik`;
    iframe.src = src;
}

function fetchCurrentWeather(url) {
    fetch(url)
        .then(response => {
            if (response.ok) {
                return response.json();
            } else {
                document.getElementById('errorMessage').textContent = 'Please enter a valid location.';
                return null;  // Resolve with null to avoid console error
            }
        })
        .then(data => {
            if (data.main == null) {
                document.getElementById('errorMessage').textContent = 'Please enter a valid location.';
                return;
            }

            document.getElementById('temperature').textContent = data.main.temp;
            document.getElementById('humidity').textContent = data.main.humidity;
            document.getElementById('weatherDescription').textContent = data.weather[0].description;

            const sunriseDate = new Date(data.sys.sunrise * 1000);
            const sunsetDate = new Date(data.sys.sunset * 1000);

            const formattedSunriseTime = sunriseDate.toLocaleTimeString().slice(0, 5);
            const formattedSunsetTime = sunsetDate.toLocaleTimeString().slice(0, 5);

            document.getElementById('sunRise').textContent = formattedSunriseTime;
            document.getElementById('sunSet').textContent = formattedSunsetTime;

            refreshMap(data.coord.lat, data.coord.lon);

            // Show the weather information
            document.getElementById('weatherInfo').classList.remove('hidden');
            document.getElementById('errorMessage').textContent = '';
        })
        .catch(error => {
            document.getElementById('errorMessage').textContent = 'Please enter a valid location.';
        });
}

if (navigator.geolocation) {
    navigator.geolocation.getCurrentPosition(
        (position) => {
            // Handle the user's current position
            var url = '/Home/GetWeatherByLatLong?lat=' + position.coords.latitude + "&lon=" + position.coords.longitude;
            fetchCurrentWeather(url);
            var url = '/Home/Get5DayForecastByLatLong?lat=' + position.coords.latitude + "&lon=" + position.coords.longitude;
            fetchNextFiveDayWeather(url);
        },
        (error) => {
            console.error(error);
        }
    );
} else {
    // Geolocation is not supported
    console.log("Not Supported");
}

function updateWeather() {
    var location = document.getElementById('locationInput').value;
    var url = '/Home/GetWeatherByLocation?location=' + encodeURIComponent(location);

    // Check if the location is not empty
    if (location !== '') {
        var url = '/Home/GetWeatherByLocation?location=' + encodeURIComponent(location);
        fetchCurrentWeather(url);
        var url = '/Home/Get5DayForecastByLocation?location=' + encodeURIComponent(location);
        fetchNextFiveDayWeather(url);
    } else {
        // Display an error message or take appropriate action for empty location
        document.getElementById('errorMessage').textContent = 'Please enter a valid location.';
    }
}

async function fetchNextFiveDayWeather(url) {
    const title = document.getElementById('forecastTitle');
    const container = document.getElementById('forecastContainer');
    try {
        const response = await fetch(url);
        const forecast = response.ok ? await response.json() : null;
        if (!Array.isArray(forecast?.list) || !Number.isFinite(forecast.city?.timezone)) {
            throw new Error('Forecast readings or city time zone missing.');
        }

        const days = summarizeDailyForecast(forecast.list, forecast.city.timezone);
        renderDailyForecast(days, title, container);
    } catch {
        renderDailyForecast([], title, container);
        document.getElementById('errorMessage').textContent = 'Please enter a valid location.';
    }
}

function summarizeDailyForecast(readings, utcOffsetSeconds) {
    const intervalSeconds = 3 * 60 * 60;
    const readingsPerDay = 8;
    const temperaturesByDate = new Map();

    for (const reading of readings) {
        if (!Number.isInteger(reading?.dt) || !Number.isFinite(reading.main?.temp)) continue;

        // Shift the UTC timestamp before taking the date so the browser's time zone is irrelevant.
        const cityTime = new Date((reading.dt + utcOffsetSeconds) * 1000);
        const date = cityTime.toISOString().slice(0, 10);
        if (!temperaturesByDate.has(date)) {
            temperaturesByDate.set(date, new Map());
        }
        temperaturesByDate.get(date).set(reading.dt, reading.main.temp);
    }

    const days = [];
    for (const date of [...temperaturesByDate.keys()].sort()) {
        const byTimestamp = temperaturesByDate.get(date);
        if (byTimestamp.size !== readingsPerDay) continue;

        const times = [...byTimestamp.keys()].sort((a, b) => a - b);
        if (!times.every((time, i) => time === times[0] + i * intervalSeconds)) continue;

        const temperatures = [...byTimestamp.values()];
        const total = temperatures.reduce((sum, temperature) => sum + temperature, 0);
        days.push({
            date,
            averageTemperature: total / temperatures.length,
            lowTemperature: Math.min(...temperatures),
            highTemperature: Math.max(...temperatures)
        });
    }
    return days;
}

function renderDailyForecast(days, title, container) {
    const cards = days.map(day => {
        const card = container.ownerDocument.createElement('div');
        card.className = 'forecastDay';
        const displayDate = `${day.date.slice(8, 10)}-${day.date.slice(5, 7)}`;
        card.innerHTML = `
            <p class="date">Date: ${displayDate}</p>
            <p class="temperature">Average Temperature:</p>
            <p class="temperature">${day.averageTemperature.toFixed(2)} °C</p>
            <p class="temperature">Highest Temperature:</p>
            <p class="temperature">${day.highTemperature.toFixed(2)} °C</p>
            <p class="temperature">Lowest Temperature:</p>
            <p class="temperature">${day.lowTemperature.toFixed(2)} °C</p>
        `;
        return card;
    });

    container.replaceChildren(...cards);
    title.textContent = days.length ? `${days.length}-Day Weather Forecast` : 'No complete forecast days available.';
}
