using EventsMVC_MIST450sec01.Models;

namespace EventsMVC_MIST450sec01.Services
{
    /// <summary>
    /// Turns raw NOAA forecast numbers into event-planning advice:
    /// a weather score for each day, a go / backup-plan decision for the event day,
    /// better alternative dates, and the business part: weather-based add-on
    /// packages (tents, heaters, fans...) with sample prices.
    /// </summary>
    public class WeatherAdvisor
    {
        // Comfort limits for each event type (guests are less forgiving than hikers)
        private record Profile(int MinHigh, int MaxHigh, int MaxWind, int MaxRain, double RainWeight);

        private static readonly Dictionary<string, Profile> Profiles = new()
        {
            ["Wedding"]            = new Profile(60, 82, 12, 15, 1.6),
            ["Birthday Party"]     = new Profile(55, 88, 15, 25, 1.2),
            ["Corporate Picnic"]   = new Profile(55, 88, 15, 25, 1.2),
            ["Concert / Festival"] = new Profile(50, 90, 18, 30, 1.2),
            ["Graduation Party"]   = new Profile(58, 85, 15, 20, 1.3),
            ["Fundraiser Run"]     = new Profile(40, 75, 20, 35, 1.0)
        };

        public EventDetailsViewModel Build(Event ev, ForecastResult forecast)
        {
            var vm = new EventDetailsViewModel { EventInfo = ev, Forecast = forecast };
            if (!forecast.Ok || forecast.Periods.Count == 0) return vm;

            var days = MergeIntoDays(forecast.Periods);
            foreach (var d in days)
            {
                d.IsEventDay = d.Date.Date == ev.EventDate.Date;
                vm.Days.Add(new DayAdvice
                {
                    Day = d,
                    Score = Score(ev.EventType, d),
                    Concerns = ConcernsFor(d)
                });
            }

            vm.EventDay = vm.Days.FirstOrDefault(a => a.Day.IsEventDay);

            List<DayForecast> relevant;
            int score;
            if (vm.EventDay != null)
            {
                relevant = new List<DayForecast> { vm.EventDay.Day };
                score = vm.EventDay.Score;
                vm.Decision = DecisionFor(ev, score);
                vm.DecisionClass = score >= 80 ? "success" : score >= 60 ? "primary" : score >= 40 ? "warning" : "danger";
                vm.BetterDays = vm.Days
                    .Where(a => !a.Day.IsEventDay && a.Score >= 70 && a.Score >= score + 15)
                    .OrderByDescending(a => a.Score)
                    .Take(3)
                    .ToList();
            }
            else
            {
                relevant = days;
                score = vm.Days.Min(a => a.Score);
                vm.WindowNote = "NOAA forecasts only reach about 7 days ahead, so there is no forecast for " +
                                ev.EventDate.ToString("MMM d") + " yet. The suggestions below use the next 7 days " +
                                "as a preview. Check back within a week of the event.";
            }

            vm.AddOns = AddOnsFor(ev, relevant);
            vm.AddOnTotal = vm.AddOns.Sum(a => a.Price ?? 0);
            vm.Services = ServicesFor(ev, relevant, score);
            return vm;
        }

        private static List<DayForecast> MergeIntoDays(List<ForecastPeriod> periods)
        {
            var result = new List<DayForecast>();
            foreach (var group in periods.GroupBy(p => p.StartTime.Date).OrderBy(g => g.Key))
            {
                var day = group.FirstOrDefault(p => p.IsDaytime);
                var night = group.FirstOrDefault(p => !p.IsDaytime);
                var main = day ?? night;

                result.Add(new DayForecast
                {
                    Date = group.Key,
                    High = main.Temperature,
                    Low = night?.Temperature,
                    PrecipChance = group.Max(p => p.PrecipChance),
                    WindMph = group.Max(p => p.WindMph),
                    Summary = main.ShortForecast,
                    Thunder = group.Any(p => (p.ShortForecast ?? "").Contains("Thunder", StringComparison.OrdinalIgnoreCase))
                });
            }
            return result;
        }

        private static int Score(string eventType, DayForecast d)
        {
            var p = Profiles.ContainsKey(eventType) ? Profiles[eventType] : Profiles["Birthday Party"];
            double score = 100;

            if (d.High < p.MinHigh) score -= (p.MinHigh - d.High) * 2.5;
            if (d.High > p.MaxHigh) score -= (d.High - p.MaxHigh) * 3;
            if (d.PrecipChance > p.MaxRain) score -= (d.PrecipChance - p.MaxRain) * p.RainWeight;
            if (d.WindMph > p.MaxWind) score -= (d.WindMph - p.MaxWind) * 3;
            if (d.Thunder) score -= 60;

            return (int)Math.Max(0, Math.Min(100, Math.Round(score)));
        }

        private static string DecisionFor(Event ev, int score)
        {
            if (score >= 80) return "Go outdoors. The forecast looks great for your " + ev.EventType.ToLower() + ".";
            if (score >= 60) return "Go outdoors with a few precautions. See the add-ons below.";
            string backup = ev.HasIndoorBackup
                ? "Get your indoor space ready and be prepared to move inside."
                : "You have no indoor backup, so rent a tent or reserve a backup venue.";
            if (score >= 40) return "Prepare a backup plan. " + backup;
            return "Weather looks poor. " + backup + " If your date is flexible, consider moving it.";
        }

        private static List<string> ConcernsFor(DayForecast d)
        {
            var list = new List<string>();
            if (d.Thunder) list.Add("Thunderstorms possible: have a lightning and shelter plan");
            if (d.PrecipChance >= 50) list.Add("Rain likely (" + d.PrecipChance + "%)");
            else if (d.PrecipChance >= 30) list.Add("Chance of showers (" + d.PrecipChance + "%)");
            if (d.WindMph >= 25) list.Add("Dangerous wind for tents (" + d.WindMph + " mph)");
            else if (d.WindMph >= 15) list.Add("Breezy (up to " + d.WindMph + " mph)");
            if (d.High >= 90) list.Add("Heat risk for guests (" + d.High + "F)");
            if (d.High <= 50) list.Add("Cold for guests (" + d.High + "F)");
            return list;
        }

        // The entrepreneurial part: packages a planner or rental company could sell.
        // Prices are SAMPLE numbers for the assignment, not real quotes.
        private List<Suggestion> AddOnsFor(Event ev, List<DayForecast> days)
        {
            int guests = ev.GuestCount;
            int maxRain = days.Max(d => d.PrecipChance);
            int maxWind = days.Max(d => d.WindMph);
            int maxHigh = days.Max(d => d.High);
            int minHigh = days.Min(d => d.High);
            bool thunder = days.Any(d => d.Thunder);
            bool sunny = days.Any(d => (d.Summary ?? "").Contains("Sunny", StringComparison.OrdinalIgnoreCase) ||
                                       (d.Summary ?? "").Contains("Clear", StringComparison.OrdinalIgnoreCase));

            int tentSqFt = (int)(Math.Ceiling(guests * 12 / 100.0) * 100);   // about 12 sq ft per seated guest
            var list = new List<Suggestion>();
            void Add(string title, string reason, decimal price) =>
                list.Add(new Suggestion { Title = title, Reason = reason, Price = price });

            if (maxRain >= 30)
            {
                Add("Tent rental (about " + tentSqFt + " sq ft)",
                    maxRain + "% chance of rain and " + guests + " guests need cover",
                    tentSqFt * 1.5m);
            }
            if (maxRain >= 50)
            {
                Add("Clear tent sidewalls", "Keeps rain and wind out but the view in", 150m);
                Add("Walkway mats", "Wet grass gets muddy fast", 120m);
            }
            if (maxRain >= 40)
            {
                int umbrellas = (int)Math.Ceiling(guests / 4.0);
                Add("Guest umbrellas (" + umbrellas + ")", "Cover for guests walking between spaces", umbrellas * 4m);
            }
            if (maxHigh >= 85)
            {
                int fans = (int)Math.Ceiling(guests / 25.0);
                int bottles = guests * 2;
                Add("Misting and pedestal fans (" + fans + ")", "High of " + maxHigh + "F", fans * 45m);
                Add("Water and ice station (" + bottles + " bottles)", "Keeps guests hydrated in the heat", bottles * 0.75m + 40m);
                if (maxRain < 30)
                {
                    Add("Shade canopy (about " + tentSqFt + " sq ft)", "Shade for " + guests + " guests", tentSqFt * 1.2m);
                }
            }
            if (minHigh <= 55)
            {
                int heaters = (int)Math.Ceiling(guests / 20.0);
                Add("Patio heaters (" + heaters + ")", "High of only " + minHigh + "F", heaters * 85m);
                Add("Hot drink station", "Coffee and cocoa keep guests warm", 150m);
            }
            if (maxWind >= 15)
            {
                Add("Tent weights and table clips", "Winds up to " + maxWind + " mph", 60m);
            }
            if (thunder)
            {
                Add("Weather monitoring and lightning plan", "Thunderstorms in the forecast", 100m);
            }
            if (sunny && maxHigh >= 75)
            {
                Add("Sunscreen and sunglasses station", "Sunny skies and warm temperatures", 50m);
            }
            return list.Take(8).ToList();
        }

        private List<Suggestion> ServicesFor(Event ev, List<DayForecast> days, int score)
        {
            var place = Uri.EscapeDataString(ev.ResolvedPlace ?? ev.Location);
            var list = new List<Suggestion>();
            void Add(string title, string reason, string query) =>
                list.Add(new Suggestion
                {
                    Title = title,
                    Reason = reason,
                    Url = "https://www.google.com/search?q=" + Uri.EscapeDataString(query) + "+near+" + place
                });

            if (score < 60 && !ev.HasIndoorBackup)
            {
                Add("Reserve an indoor backup venue", "No indoor space and the weather looks risky", "event venue rental");
            }
            if (days.Any(d => d.PrecipChance >= 40 || d.Thunder))
            {
                Add("Look at event cancellation insurance", "Rain or storms could force a cancellation", "event cancellation insurance");
            }
            if (days.Any(d => d.High >= 88))
            {
                Add("Hire an extra staff member for shade and water", "Hot day means guests need more support", "event staffing");
            }
            if (list.Count == 0)
            {
                Add("Book a local event rental company", "Weather looks good. Lock in tables, chairs and decor", "event rental company");
            }
            return list;
        }
    }
}
