using EventsMVC_MIST450sec01.Models;
using Microsoft.EntityFrameworkCore;

namespace EventsMVC_MIST450sec01.Data
{
    public class EventsDbContext : DbContext
    {
        public EventsDbContext(DbContextOptions<EventsDbContext> options) : base(options)
        {
        }

        public DbSet<Event> Events { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Sample data so the app is not empty on first run
            modelBuilder.Entity<Event>().HasData(
                new Event
                {
                    EventId = 1,
                    Name = "Smith-Jones Wedding",
                    Location = "Morgantown, WV",
                    ResolvedPlace = "Morgantown, West Virginia",
                    Latitude = 39.6295,
                    Longitude = -79.9559,
                    EventType = "Wedding",
                    EventDate = new DateTime(2026, 12, 5),
                    GuestCount = 120,
                    HasIndoorBackup = false,
                    Notes = "Ceremony on the lawn at 4pm. Reception in the garden."
                },
                new Event
                {
                    EventId = 2,
                    Name = "Company Holiday Picnic",
                    Location = "Pittsburgh, PA",
                    ResolvedPlace = "Pittsburgh, Pennsylvania",
                    Latitude = 40.4406,
                    Longitude = -79.9959,
                    EventType = "Corporate Picnic",
                    EventDate = new DateTime(2026, 12, 7),
                    GuestCount = 200,
                    HasIndoorBackup = true,
                    Notes = "Pavilion has room for 80 people indoors."
                },
                new Event
                {
                    EventId = 3,
                    Name = "Class Graduation Party",
                    Location = "Charleston, WV",
                    ResolvedPlace = "Charleston, West Virginia",
                    Latitude = 38.3498,
                    Longitude = -81.6326,
                    EventType = "Graduation Party",
                    EventDate = new DateTime(2026, 12, 12),
                    GuestCount = 60,
                    HasIndoorBackup = false,
                    Notes = "Backyard party, food truck booked."
                });
        }
    }
}
