namespace EventsMVC_MIST450sec01.Models
{
    // One 12-hour period from the NOAA/NWS forecast
    public class ForecastPeriod
    {
        public string Name { get; set; }
        public DateTime StartTime { get; set; }   // local clock time at the event location
        public bool IsDaytime { get; set; }
        public int Temperature { get; set; }      // degrees F
        public int PrecipChance { get; set; }     // percent
        public int WindMph { get; set; }          // highest number in the wind range
        public string ShortForecast { get; set; }
        public string DetailedForecast { get; set; }
    }

    public class ForecastResult
    {
        public string Location { get; set; }
        public List<ForecastPeriod> Periods { get; set; } = new();
        public string Error { get; set; }
        public bool Ok => Error == null;
    }

    // One calendar day (day period + following night period merged)
    public class DayForecast
    {
        public DateTime Date { get; set; }
        public int High { get; set; }
        public int? Low { get; set; }
        public int PrecipChance { get; set; }
        public int WindMph { get; set; }
        public string Summary { get; set; }
        public bool Thunder { get; set; }
        public bool IsEventDay { get; set; }
    }

    public class DayAdvice
    {
        public DayForecast Day { get; set; }
        public int Score { get; set; }
        public List<string> Concerns { get; set; } = new();

        public string Rating => RatingFor(Score);

        public static string RatingFor(int score) =>
            score >= 80 ? "Great" : score >= 60 ? "Good" : score >= 40 ? "Risky" : "Poor";

        public static string BadgeFor(int score) =>
            score >= 80 ? "bg-success" : score >= 60 ? "bg-primary" : score >= 40 ? "bg-warning text-dark" : "bg-danger";
    }

    // One add-on package or service the planner could sell or book
    public class Suggestion
    {
        public string Title { get; set; }
        public string Reason { get; set; }
        public decimal? Price { get; set; }   // sample price, only for add-ons
        public string Url { get; set; }       // only for outside services
    }

    public class EventDetailsViewModel
    {
        public Event EventInfo { get; set; }
        public ForecastResult Forecast { get; set; }
        public List<DayAdvice> Days { get; set; } = new();
        public DayAdvice EventDay { get; set; }
        public string Decision { get; set; }
        public string DecisionClass { get; set; }
        public List<DayAdvice> BetterDays { get; set; } = new();
        public List<Suggestion> AddOns { get; set; } = new();
        public decimal AddOnTotal { get; set; }
        public List<Suggestion> Services { get; set; } = new();
        public string WindowNote { get; set; }
    }
}
