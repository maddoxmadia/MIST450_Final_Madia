# EventCast (EventsMVC_MIST450sec01)

ASP.NET Core MVC app (.NET 9) built like the class Books project: `Models`, `Data` (DbContext), `Controllers`, `Views`, EF Core with SQL Server and migrations. It helps event planners use live NOAA / National Weather Service forecasts.

- **CRUD:** create, view, edit, delete events (`EventController`)
- **Search:** keyword search (name, location, notes) plus an event type filter on the Events page
- **NOAA data:** 7-day forecast from api.weather.gov for each event, with a weather score for the event type, a go-outdoors or backup-plan verdict, and better alternate dates
- **Entrepreneurial angle:** weather-based add-on packages (tents, heaters, fans, and more) sized to the guest count, with sample prices and total estimated add-on revenue

## Run it

1. Start SQL Server (Docker `sa` login matches `DefaultConnection` in appsettings.json). On Windows with Visual Studio you can switch Program.cs to use `LocalDbConnection`.
2. Create the database. In Visual Studio, open Tools > NuGet Package Manager > Package Manager Console:

```
Add-Migration InitialCreate
Update-Database
```

Or from a terminal in the project folder:

```
dotnet ef migrations add InitialCreate
dotnet ef database update
```

3. Run with `dotnet run` (or press the green button in Visual Studio). Three sample events are added by the migration.

## Settings (appsettings.json)

- `ConnectionStrings:DefaultConnection`: SQL Server connection string
- `Noaa:UserAgent`: NOAA asks apps to identify themselves. Put your email in it.

## Files

- `Models/Event.cs`: the Event model (like Book.cs)
- `Data/EventsDbContext.cs`: DbContext with seed data (like BooksDbContext.cs)
- `Controllers/EventController.cs`: CRUD and search
- `Views/Event/`: Index, Details, Create, Edit, Delete
- `Services/NoaaService.cs`: NOAA API calls
- `Services/GeocodingService.cs`: location to coordinates
- `Services/WeatherAdvisor.cs`: scores, verdict, add-ons, services
- `EventCast_NOAA_Summary.docx`: written summary for the assignment
