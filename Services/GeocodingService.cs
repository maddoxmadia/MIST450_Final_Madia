using System.Text.Json;

namespace EventsMVC_MIST450sec01.Services
{
    public record GeoResult(double Latitude, double Longitude, string Place);

    /// <summary>
    /// NOAA's API needs latitude/longitude, so we turn "Moab, UT" into coordinates
    /// with the free Open-Meteo geocoding API (no key needed).
    /// </summary>
    public class GeocodingService
    {
        private readonly HttpClient _http;

        private static readonly Dictionary<string, string> States = new(StringComparer.OrdinalIgnoreCase)
        {
            ["AL"] = "Alabama", ["AK"] = "Alaska", ["AZ"] = "Arizona", ["AR"] = "Arkansas", ["CA"] = "California",
            ["CO"] = "Colorado", ["CT"] = "Connecticut", ["DE"] = "Delaware", ["FL"] = "Florida", ["GA"] = "Georgia",
            ["HI"] = "Hawaii", ["ID"] = "Idaho", ["IL"] = "Illinois", ["IN"] = "Indiana", ["IA"] = "Iowa",
            ["KS"] = "Kansas", ["KY"] = "Kentucky", ["LA"] = "Louisiana", ["ME"] = "Maine", ["MD"] = "Maryland",
            ["MA"] = "Massachusetts", ["MI"] = "Michigan", ["MN"] = "Minnesota", ["MS"] = "Mississippi", ["MO"] = "Missouri",
            ["MT"] = "Montana", ["NE"] = "Nebraska", ["NV"] = "Nevada", ["NH"] = "New Hampshire", ["NJ"] = "New Jersey",
            ["NM"] = "New Mexico", ["NY"] = "New York", ["NC"] = "North Carolina", ["ND"] = "North Dakota", ["OH"] = "Ohio",
            ["OK"] = "Oklahoma", ["OR"] = "Oregon", ["PA"] = "Pennsylvania", ["RI"] = "Rhode Island", ["SC"] = "South Carolina",
            ["SD"] = "South Dakota", ["TN"] = "Tennessee", ["TX"] = "Texas", ["UT"] = "Utah", ["VT"] = "Vermont",
            ["VA"] = "Virginia", ["WA"] = "Washington", ["WV"] = "West Virginia", ["WI"] = "Wisconsin", ["WY"] = "Wyoming",
            ["DC"] = "District of Columbia"
        };

        public GeocodingService(HttpClient http)
        {
            _http = http;
            _http.Timeout = TimeSpan.FromSeconds(15);
        }

        // Returns null when nothing in the U.S. matches
        public async Task<GeoResult> FindAsync(string destination)
        {
            if (string.IsNullOrWhiteSpace(destination)) return null;

            var parts = destination.Split(',', 2, StringSplitOptions.TrimEntries);
            var city = parts[0];
            string stateHint = parts.Length > 1 ? parts[1] : null;
            if (stateHint != null && States.TryGetValue(stateHint, out var full)) stateHint = full;

            var url = "https://geocoding-api.open-meteo.com/v1/search?count=15&language=en&format=json&name=" +
                      Uri.EscapeDataString(city);

            try
            {
                using var response = await _http.GetAsync(url);
                if (!response.IsSuccessStatusCode) return null;
                using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                if (!doc.RootElement.TryGetProperty("results", out var results)) return null;

                GeoResult firstUs = null;
                foreach (var r in results.EnumerateArray())
                {
                    if (!r.TryGetProperty("country_code", out var cc) || cc.GetString() != "US") continue;

                    var name = r.GetProperty("name").GetString();
                    var admin1 = r.TryGetProperty("admin1", out var a) ? a.GetString() : "";
                    var geo = new GeoResult(r.GetProperty("latitude").GetDouble(),
                                            r.GetProperty("longitude").GetDouble(),
                                            name + ", " + admin1);

                    if (firstUs == null) firstUs = geo;
                    if (stateHint != null && admin1 != null &&
                        admin1.Contains(stateHint, StringComparison.OrdinalIgnoreCase))
                    {
                        return geo;
                    }
                }
                return stateHint == null ? firstUs : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
