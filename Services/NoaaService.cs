using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using EventsMVC_MIST450sec01.Models;

namespace EventsMVC_MIST450sec01.Services
{
    /// <summary>
    /// Talks to the free NOAA / National Weather Service API (https://api.weather.gov).
    /// Step 1: /points/{lat},{lon} tells us which forecast grid the location is in.
    /// Step 2: the forecast URL from step 1 returns 12-hour forecast periods for ~7 days.
    /// </summary>
    public class NoaaService
    {
        private readonly HttpClient _http;
        private readonly IMemoryCache _cache;

        public NoaaService(HttpClient http, IMemoryCache cache, IConfiguration config)
        {
            _http = http;
            _cache = cache;
            _http.BaseAddress = new Uri("https://api.weather.gov/");
            _http.Timeout = TimeSpan.FromSeconds(20);
            // NOAA requires a User-Agent that identifies the app
            var agent = config["Noaa:UserAgent"];
            if (string.IsNullOrWhiteSpace(agent)) agent = "EventCast Student Project";
            _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", agent);
            _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/geo+json");
        }

        public async Task<ForecastResult> GetForecastAsync(double lat, double lon)
        {
            var inv = CultureInfo.InvariantCulture;
            var latText = lat.ToString("F4", inv);
            var lonText = lon.ToString("F4", inv);
            var cacheKey = "forecast:" + latText + ":" + lonText;

            // Cache for 30 minutes so we are polite to NOAA and the page loads fast
            if (_cache.TryGetValue(cacheKey, out ForecastResult cached)) return cached;

            var result = new ForecastResult();
            try
            {
                string forecastUrl;
                using (var points = await GetJsonAsync("points/" + latText + "," + lonText))
                {
                    var props = points.RootElement.GetProperty("properties");
                    forecastUrl = props.GetProperty("forecast").GetString();

                    if (props.TryGetProperty("relativeLocation", out var rel) &&
                        rel.TryGetProperty("properties", out var relProps))
                    {
                        result.Location = relProps.GetProperty("city").GetString() + ", " +
                                          relProps.GetProperty("state").GetString();
                    }
                }

                using (var forecast = await GetJsonAsync(forecastUrl))
                {
                    var periods = forecast.RootElement.GetProperty("properties").GetProperty("periods");
                    foreach (var p in periods.EnumerateArray())
                    {
                        int precip = 0;
                        if (p.TryGetProperty("probabilityOfPrecipitation", out var pp) &&
                            pp.ValueKind == JsonValueKind.Object &&
                            pp.TryGetProperty("value", out var pv) &&
                            pv.ValueKind == JsonValueKind.Number)
                        {
                            precip = (int)Math.Round(pv.GetDouble());
                        }

                        result.Periods.Add(new ForecastPeriod
                        {
                            Name = p.GetProperty("name").GetString(),
                            StartTime = p.GetProperty("startTime").GetDateTimeOffset().DateTime,
                            IsDaytime = p.GetProperty("isDaytime").GetBoolean(),
                            Temperature = (int)Math.Round(p.GetProperty("temperature").GetDouble()),
                            PrecipChance = precip,
                            WindMph = ParseWind(p.GetProperty("windSpeed").GetString()),
                            ShortForecast = p.GetProperty("shortForecast").GetString(),
                            DetailedForecast = p.GetProperty("detailedForecast").GetString()
                        });
                    }
                }

                _cache.Set(cacheKey, result, TimeSpan.FromMinutes(30));
            }
            catch (Exception ex)
            {
                result.Error = "Could not load the NOAA forecast right now (" + ex.Message +
                               "). NOAA only covers U.S. locations. Refresh to try again.";
            }
            return result;
        }

        // NOAA gives wind as text such as "5 to 10 mph" or "15 mph"; keep the largest number
        private static int ParseWind(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int max = 0;
            foreach (Match m in Regex.Matches(text, @"\d+"))
            {
                max = Math.Max(max, int.Parse(m.Value));
            }
            return max;
        }

        // Small retry loop: api.weather.gov occasionally returns a temporary 500
        private async Task<JsonDocument> GetJsonAsync(string url)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    using var response = await _http.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var stream = await response.Content.ReadAsStreamAsync();
                        return await JsonDocument.ParseAsync(stream);
                    }
                    if (attempt >= 2)
                    {
                        throw new HttpRequestException("NOAA returned status " + (int)response.StatusCode);
                    }
                }
                catch (HttpRequestException) when (attempt < 2)
                {
                    // fall through and retry once
                }
                await Task.Delay(600);
            }
        }
    }
}
