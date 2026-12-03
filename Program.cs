using EventsMVC_MIST450sec01.Data;
using EventsMVC_MIST450sec01.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();

// Use "LocalDbConnection" instead of "DefaultConnection" if you are on Windows with Visual Studio LocalDB
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<EventsDbContext>(options => options.UseSqlServer(connectionString));

// NOAA forecast + geocoding services
builder.Services.AddHttpClient<NoaaService>();
builder.Services.AddHttpClient<GeocodingService>();
builder.Services.AddSingleton<WeatherAdvisor>();

var app = builder.Build();

// Apply any pending migrations so the database is created on first run
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EventsDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
