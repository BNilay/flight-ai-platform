using FlightAI.Entities;
using FlightAI.DataAccess;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.API;

public static class AdminAccess
{
    public static async Task<bool> CanAccessAirlineAsync(ApplicationUser user, string airline, UserManager<ApplicationUser> users) =>
        await users.IsInRoleAsync(user, AccessRoles.GeneralAdmin) ||
        (await users.IsInRoleAsync(user, AccessRoles.AirlineManager) && string.Equals(user.ManagedAirline, airline, StringComparison.Ordinal));

    // Read current roles from the database, not an outdated role claim in a cookie.
    public static void MapAdminAccess(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin").RequireAuthorization();
        group.MapGet("/access", async (HttpContext context, UserManager<ApplicationUser> users) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            if (await users.IsInRoleAsync(user, AccessRoles.GeneralAdmin))
                return Results.Ok(new { role = AccessRoles.GeneralAdmin, airline = (string?)null });
            if (await users.IsInRoleAsync(user, AccessRoles.AirlineManager) && !string.IsNullOrWhiteSpace(user.ManagedAirline))
                return Results.Ok(new { role = AccessRoles.AirlineManager, airline = user.ManagedAirline });
            return Results.Forbid();
        });
        group.MapGet("/airlines/{airline}/access", async (string airline, HttpContext context, UserManager<ApplicationUser> users) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            if (await CanAccessAirlineAsync(user, airline, users))
                return Results.Ok(new { airline });
            return Results.Forbid();
        });
        group.MapGet("/overview", async (HttpContext context, UserManager<ApplicationUser> users, FlightAiDbContext db, CancellationToken ct) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            var general = await users.IsInRoleAsync(user, AccessRoles.GeneralAdmin);
            var airline = user.ManagedAirline;
            if (!general && (string.IsNullOrWhiteSpace(airline) || !await users.IsInRoleAsync(user, AccessRoles.AirlineManager)))
                return Results.Forbid();

            context.Response.Headers.CacheControl = "no-store";
            var now = DateTimeOffset.UtcNow;
            var reservations = db.Reservations.AsNoTracking().AsQueryable();
            if (!general)
                reservations = reservations.Where(r => r.Airline == airline || db.ReservationLegs.Any(l => l.ReservationId == r.Id && l.Direction == 1 && l.Airline == airline));
            var counts = await reservations.GroupBy(_ => 1).Select(g => new {
                total = g.Count(),
                pending = g.Count(r => r.Status == ReservationStatus.Pending && r.ExpiresAt > now),
                confirmed = g.Count(r => r.Status == ReservationStatus.Confirmed),
                expired = g.Count(r => r.Status == ReservationStatus.Expired || (r.Status == ReservationStatus.Pending && r.ExpiresAt <= now)),
                campaignUsed = g.Count(r => r.Status == ReservationStatus.Confirmed && r.CampaignId != null)
            }).SingleOrDefaultAsync(ct);
            if (general)
                return Results.Ok(new { role = AccessRoles.GeneralAdmin, airline = (string?)null,
                    userCount = await db.ApplicationUsers.CountAsync(ct), reservations = counts ?? new { total = 0, pending = 0, confirmed = 0, expired = 0, campaignUsed = 0 } });

            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
            var maxDate = today.AddDays(49);
            var offerCount = await db.DemoFlights.AsNoTracking().CountAsync(f => f.FlightOffer.Airline == airline && f.DepartureDate > today && f.DepartureDate <= maxDate && f.DepartureDate == today.AddDays(f.FlightOffer.DaysLeft), ct);
            // A round trip with the same airline in both directions counts as one reservation.
            return Results.Ok(new { role = AccessRoles.AirlineManager, airline, flightOfferCount = offerCount,
                reservations = counts is null ? new { total = 0, pending = 0, confirmed = 0, expired = 0 } : new { counts.total, counts.pending, counts.confirmed, counts.expired } });
        });
    }
}
