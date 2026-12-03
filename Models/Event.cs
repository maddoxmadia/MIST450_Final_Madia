using System.ComponentModel.DataAnnotations;

namespace EventsMVC_MIST450sec01.Models
{
    public static class EventTypes
    {
        public static readonly string[] All =
        {
            "Wedding", "Birthday Party", "Corporate Picnic", "Concert / Festival", "Graduation Party", "Fundraiser Run"
        };
    }

    public class Event : IValidatableObject
    {
        [Key]
        public int EventId { get; set; }

        [Required, StringLength(80)]
        [Display(Name = "Event name")]
        public string Name { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Location (City, ST)")]
        public string Location { get; set; }

        [Required]
        [Display(Name = "Event type")]
        public string EventType { get; set; } = "Wedding";

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Event date")]
        public DateTime EventDate { get; set; } = DateTime.Today.AddDays(3);

        [Range(1, 5000)]
        [Display(Name = "Guest count")]
        public int GuestCount { get; set; } = 50;

        [Display(Name = "Indoor backup space available")]
        public bool HasIndoorBackup { get; set; }

        [StringLength(500)]
        public string Notes { get; set; }

        // Filled in automatically from the location (geocoding) so NOAA can be called
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string ResolvedPlace { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!EventTypes.All.Contains(EventType))
            {
                yield return new ValidationResult("Pick one of the listed event types.",
                    new[] { nameof(EventType) });
            }
        }
    }
}
