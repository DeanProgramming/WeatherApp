'use strict';

const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const { join } = require('node:path');
const { runInNewContext } = require('node:vm');

// Jest provides test globally. Node's built-in runner works without an npm install.
const test = globalThis.test ?? require('node:test').test;

// IndexPage.js is a classic browser script. Load the real function without geolocation.
const scriptPath = join(__dirname, '..', 'DeanH-WeatherApp', 'wwwroot', 'js', 'IndexPage.js');
const page = { navigator: {} };
runInNewContext(readFileSync(scriptPath, 'utf8'), page, { filename: scriptPath });
const { summarizeDailyForecast } = page;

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