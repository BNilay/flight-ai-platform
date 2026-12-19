using FlightAI.DataAccess;
using FlightAI.API;
using Microsoft.EntityFrameworkCore;
using FlightAI.Entities;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using FlightAI.Business;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("FlightAI")
    ?? throw new InvalidOperationException("FlightAI connection string is missing.");
builder.Services.AddDbContext<FlightAiDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<RankingProfileService>();
builder.Services.AddScoped<CampaignService>();
builder.Services.AddHttpClient("route-model", client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:8765/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
}).AddEntityFrameworkStores<FlightAiDbContext>().AddDefaultTokenProviders();
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddAuthorization();
builder.Services.AddSingleton<DemoCalendarState>();
builder.Services.AddHostedService<DemoCalendarWorker>();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "FlightAI.API.xml")));
}

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapGet("/health", async (FlightAiDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        await db.Database.CloseConnectionAsync();
        return Results.Ok(new { status = "healthy", database = "connected" });
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
        app.Logger.LogError(exception, "Database health check failed");
        return Results.Json(new { status = "unhealthy", database = "unavailable" }, statusCode: 503);
    }
});
app.MapAuthEndpoints();
app.MapRankingProfileEndpoints();
app.MapRouteRecommendationEndpoints();
app.MapReservationEndpoints();
app.MapDiscoveryEndpoints();
app.MapCampaignEndpoints();
app.MapAdminAccess();
app.MapAdminReservations();
app.MapAdminCampaigns();
app.MapGet("/api/flights", async (string? origin, string? destination, DateOnly? date, string? sort, int? page,
    FlightAiDbContext db, DemoCalendarState calendar, HttpContext context, RankingProfileService profiles,
    CancellationToken cancellationToken) =>
{
    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(origin)) errors["origin"] = ["Kalkış şehri zorunludur."];
    if (string.IsNullOrWhiteSpace(destination)) errors["destination"] = ["Varış şehri zorunludur."];
    if (!string.IsNullOrWhiteSpace(origin) && !string.IsNullOrWhiteSpace(destination) &&
        string.Equals(origin.Trim(), destination.Trim(), StringComparison.OrdinalIgnoreCase))
        errors["destination"] = ["Kalkış ve varış şehirleri farklı olmalıdır."];
    var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
    if (date is null || date <= today || date > today.AddDays(49))
        errors["date"] = ["Tarih yarından başlayarak 49 gün içinde olmalıdır."];
    var sortBy = sort ?? "price";
    var pageNumber = page ?? 1;
    const int pageSize = 20;
    if (sortBy is not ("price" or "duration" or "personalized")) errors["sort"] = ["Sıralama price, duration veya personalized olmalıdır."];
    if (pageNumber < 1 || pageNumber > 100000) errors["page"] = ["Sayfa numarası 1 ile 100000 arasında olmalıdır."];
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (sortBy == "personalized" && (context.User.Identity?.IsAuthenticated != true || userId is null))
        return Results.Unauthorized();
    if (!calendar.IsReady(today)) return Results.Json(new { error = "Uçuş takvimi hazırlanıyor, lütfen tekrar deneyin." }, statusCode: 503);
    var from = origin!.Trim();
    var to = destination!.Trim();
    var daysLeft = date!.Value.DayNumber - today.DayNumber;
    var searchTime = DateTimeOffset.UtcNow;
    var query = db.DemoFlights.AsNoTracking()
        .Where(f => f.DepartureDate == date && f.FlightOffer.DaysLeft == daysLeft &&
            f.FlightOffer.OriginCity == from && f.FlightOffer.DestinationCity == to &&
            db.Reservations.Count(r => r.DepartureDate == f.DepartureDate && r.Airline == f.FlightOffer.Airline && r.FlightCode == f.FlightOffer.FlightCode && r.OriginCity == f.FlightOffer.OriginCity && r.DestinationCity == f.FlightOffer.DestinationCity && r.CabinClass == f.FlightOffer.CabinClass &&
                (r.Status == ReservationStatus.Confirmed || (r.Status == ReservationStatus.Pending && r.ExpiresAt > searchTime))) +
            db.ReservationLegs.Count(l => l.DepartureDate == f.DepartureDate && l.Airline == f.FlightOffer.Airline && l.FlightCode == f.FlightOffer.FlightCode && l.OriginCity == f.FlightOffer.OriginCity && l.DestinationCity == f.FlightOffer.DestinationCity && l.CabinClass == f.FlightOffer.CabinClass && l.Direction == 1 &&
                (l.Reservation.Status == ReservationStatus.Confirmed || (l.Reservation.Status == ReservationStatus.Pending && l.Reservation.ExpiresAt > searchTime))) <
            (f.FlightOffer.CabinClass == "Economy" ? SeatPlan.EconomyCapacity : f.FlightOffer.CabinClass == "Business" ? SeatPlan.BusinessCapacity : 0));
    if (sortBy == "personalized")
    {
        context.Response.Headers.CacheControl = "no-store";
        var candidates = await query.Select(f => new
        {
            id = f.Id, offerId = f.FlightOfferId, date = f.DepartureDate,
            origin = f.FlightOffer.OriginCity, destination = f.FlightOffer.DestinationCity,
            airline = f.FlightOffer.Airline, flightCode = f.FlightOffer.FlightCode,
            departure = f.FlightOffer.DepartureCategory, arrival = f.FlightOffer.ArrivalCategory,
            durationHours = f.FlightOffer.DurationHours, cabinClass = f.FlightOffer.CabinClass,
            stops = f.FlightOffer.Stops, price = f.FlightOffer.Price
        }).ToListAsync(cancellationToken);
        var profile = await profiles.BuildAsync(userId!, today, cancellationToken);
        var ranked = FlightRanker.Rank(candidates.Select(f => new FlightCandidate(f.offerId, (double)f.price,
            f.durationHours, f.cabinClass, f.airline)).ToArray(), profile);
        var byId = candidates.ToDictionary(f => f.offerId, StringComparer.Ordinal);
        var selected = ranked.Skip((pageNumber - 1) * pageSize).Take(pageSize).Select(r =>
        {
            var f = byId[r.OfferId];
            return new { f.id, f.offerId, f.date, f.origin, f.destination, f.airline, f.flightCode,
                f.departure, f.arrival, f.durationHours, f.cabinClass, f.stops, f.price, rankingScore = r.RankingScore };
        }).ToArray();
        return Results.Ok(new { simulation = true, currencyAssumption = "INR", sort = sortBy,
            ordering = profile.HistoryCount == 0 ? "price_fallback" : "personalized", page = pageNumber,
            pageSize, total = candidates.Count, totalPages = (candidates.Count + pageSize - 1) / pageSize,
            count = selected.Length, flights = selected });
    }
    var total = await query.CountAsync(cancellationToken);
    var ordered = sortBy == "duration"
        ? query.OrderBy(f => f.FlightOffer.DurationHours).ThenBy(f => f.FlightOffer.Price).ThenBy(f => f.FlightOfferId)
        : query.OrderBy(f => f.FlightOffer.Price).ThenBy(f => f.FlightOffer.DurationHours).ThenBy(f => f.FlightOfferId);
    var flights = await ordered.Skip((pageNumber - 1) * pageSize).Take(pageSize)
        .Select(f => new
        {
            id = f.Id, offerId = f.FlightOfferId, date = f.DepartureDate,
            origin = f.FlightOffer.OriginCity, destination = f.FlightOffer.DestinationCity,
            airline = f.FlightOffer.Airline, flightCode = f.FlightOffer.FlightCode,
            departure = f.FlightOffer.DepartureCategory, arrival = f.FlightOffer.ArrivalCategory,
            durationHours = f.FlightOffer.DurationHours, cabinClass = f.FlightOffer.CabinClass,
            stops = f.FlightOffer.Stops, price = f.FlightOffer.Price
        }).ToListAsync(cancellationToken);
    return Results.Ok(new { simulation = true, currencyAssumption = "INR", sort = sortBy, page = pageNumber,
        pageSize, total, totalPages = (total + pageSize - 1) / pageSize, count = flights.Count, flights });
});
app.Run();
