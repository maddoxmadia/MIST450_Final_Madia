using EventsMVC_MIST450sec01.Data;
using EventsMVC_MIST450sec01.Models;
using EventsMVC_MIST450sec01.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventsMVC_MIST450sec01.Controllers
{
    public class EventController : Controller
    {
        private readonly EventsDbContext _context;
        private readonly NoaaService _noaa;
        private readonly GeocodingService _geo;
        private readonly WeatherAdvisor _advisor;

        public EventController(EventsDbContext context, NoaaService noaa, GeocodingService geo, WeatherAdvisor advisor)
        {
            _context = context;
            _noaa = noaa;
            _geo = geo;
            _advisor = advisor;
        }

        // READ (list) + SEARCH
        public async Task<IActionResult> Index(string search, string eventType)
        {
            var query = _context.Events.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = "%" + search.Trim() + "%";
                query = query.Where(e => EF.Functions.Like(e.Name, pattern) ||
                                         EF.Functions.Like(e.Location, pattern) ||
                                         EF.Functions.Like(e.Notes, pattern));
            }
            if (!string.IsNullOrWhiteSpace(eventType))
            {
                query = query.Where(e => e.EventType == eventType);
            }

            ViewBag.Search = search;
            ViewBag.EventType = eventType;
            return View(await query.OrderBy(e => e.EventDate).ToListAsync());
        }

        // READ (one event) + live NOAA forecast
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound();

            if (ev.Latitude == null || ev.Longitude == null)
            {
                return View(new EventDetailsViewModel
                {
                    EventInfo = ev,
                    Forecast = new ForecastResult { Error = "This event has no coordinates yet. Edit the event and save it again." }
                });
            }

            var forecast = await _noaa.GetForecastAsync(ev.Latitude.Value, ev.Longitude.Value);
            return View(_advisor.Build(ev, forecast));
        }

        // CREATE
        public IActionResult Create()
        {
            return View(new Event());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Location,EventType,EventDate,GuestCount,HasIndoorBackup,Notes")] Event ev)
        {
            if (ModelState.IsValid)
            {
                var place = await _geo.FindAsync(ev.Location);
                if (place == null)
                {
                    ModelState.AddModelError(nameof(Event.Location),
                        "Could not find that U.S. location. Try the format 'City, ST'.");
                }
                else
                {
                    ev.Latitude = place.Latitude;
                    ev.Longitude = place.Longitude;
                    ev.ResolvedPlace = place.Place;
                    _context.Add(ev);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Details), new { id = ev.EventId });
                }
            }
            return View(ev);
        }

        // UPDATE
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound();
            return View(ev);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("EventId,Name,Location,EventType,EventDate,GuestCount,HasIndoorBackup,Notes")] Event form)
        {
            if (id != form.EventId) return NotFound();
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound();

            if (ModelState.IsValid)
            {
                bool locationChanged = !string.Equals(ev.Location, form.Location,
                    StringComparison.OrdinalIgnoreCase) || ev.Latitude == null;

                if (locationChanged)
                {
                    var place = await _geo.FindAsync(form.Location);
                    if (place == null)
                    {
                        ModelState.AddModelError(nameof(Event.Location),
                            "Could not find that U.S. location. Try the format 'City, ST'.");
                        return View(form);
                    }
                    ev.Latitude = place.Latitude;
                    ev.Longitude = place.Longitude;
                    ev.ResolvedPlace = place.Place;
                }

                ev.Name = form.Name;
                ev.Location = form.Location;
                ev.EventType = form.EventType;
                ev.EventDate = form.EventDate;
                ev.GuestCount = form.GuestCount;
                ev.HasIndoorBackup = form.HasIndoorBackup;
                ev.Notes = form.Notes;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Details), new { id = ev.EventId });
            }
            return View(form);
        }

        // DELETE
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound();
            return View(ev);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ev = await _context.Events.FindAsync(id);
            if (ev != null)
            {
                _context.Events.Remove(ev);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
