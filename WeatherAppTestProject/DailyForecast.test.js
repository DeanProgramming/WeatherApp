'use strict';

const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const { join } = require('node:path');
const { runInNewContext } = require('node:vm');

// Jest provides test globally. Node's built-in runner works without an npm install.
const test = globalThis.test ?? require('node:test').test;

// IndexPage.js is a classic browser script. Load the page functions without geolocation.
const scriptPath = join(__dirname, '..', 'DeanH-WeatherApp', 'wwwroot', 'js', 'IndexPage.js');
const script = readFileSync(scriptPath, 'utf8');

function loadPage(document) {
    const page = { navigator: {}, document };
    runInNewContext(script, page, { filename: scriptPath });
    return page;
}

const { formatCityTime, summarizeDailyForecast } = loadPage();
const hour = 3600;

function readingsFrom(startUtc, temperatures) {
    const start = Date.parse(startUtc) / 1000;
    return temperatures.map((temp, index) => ({
        dt: start + index * 3 * hour,
        main: { temp }
    }));
}

test('a complete day reports the mean, low and high even for sub-zero temperatures', () => {
    const readings = readingsFrom('2026-01-12T00:00:00Z', [-5, -3, -1, 2, 8, 4, 2, 1]);

    const days = summarizeDailyForecast(readings, 0);

    assert.equal(days.length, 1);
    assert.equal(days[0].date, '2026-01-12');
    assert.equal(days[0].averageTemperature, 1);
    assert.equal(days[0].lowTemperature, -5);
    assert.equal(days[0].highTemperature, 8);
});

test('the city offset groups a full local day across the UTC year boundary', () => {
    // At UTC+3 the first reading belongs to midnight on 1 January.
    const readings = readingsFrom('2025-12-31T21:00:00Z', [1, 2, 3, 4, 5, 6, 7, 8]);

    const days = summarizeDailyForecast(readings, 3 * hour);

    assert.equal(days.length, 1);
    assert.equal(days[0].date, '2026-01-01');
    assert.equal(days[0].averageTemperature, 4.5);
});

test('a duplicate cannot fill a missing interval and the next complete day is kept', () => {
    const incomplete = readingsFrom('2026-01-12T00:00:00Z', [1, 2, 3, 4, 5, 6, 7]);
    const complete = readingsFrom('2026-01-13T00:00:00Z', [10, 11, 12, 13, 14, 15, 16, 17]);
    const readings = [...incomplete, incomplete[2], ...complete].reverse();

    const days = summarizeDailyForecast(readings, 0);

    assert.equal(days.length, 1);
    assert.equal(days[0].date, '2026-01-13');
    assert.equal(days[0].averageTemperature, 13.5);
});

test('the current weather panel shows sunrise and sunset in the searched city', () => {
    const fields = {
        temperature: {}, humidity: {}, weatherDescription: {}, sunRise: {}, sunSet: {},
        mapIframe: {}, weatherInfo: { classList: { remove() { } } }
    };
    const browser = loadPage({ getElementById: id => fields[id] });

    browser.renderCurrentWeather({
        coord: { lat: -34.6, lon: -58.4 },
        main: { temp: 12, humidity: 50 },
        weather: [{ description: 'clear sky' }],
        timezone: -3 * hour,
        sys: {
            sunrise: Date.parse('2026-06-01T11:30:00Z') / 1000,
            sunset: Date.parse('2026-06-01T21:45:00Z') / 1000
        }
    });

    assert.equal(fields.sunRise.textContent, '08:30');
    assert.equal(fields.sunSet.textContent, '18:45');
});

test('city time handles fractional offsets and midnight in either direction', () => {
    const evening = Date.parse('2026-12-31T18:20:00Z') / 1000;
    const morning = Date.parse('2027-01-01T02:15:00Z') / 1000;

    assert.equal(formatCityTime(evening, 5.75 * hour), '00:05');
    assert.equal(formatCityTime(morning, -3.5 * hour), '22:45');
    assert.equal(formatCityTime(morning, 0), '02:15');
});

test('missing sun events and missing offsets are shown as unavailable', () => {
    assert.equal(formatCityTime(null, 0), 'Unavailable');
    assert.equal(formatCityTime(1780285800, null), 'Unavailable');
    assert.equal(formatCityTime(undefined, hour), 'Unavailable');
});
