using System.Security.Claims;
using FlightAI.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.API;

public static class CampaignEndpoints
{
    public static void MapCampaignEndpoints(this WebApplication app)
    {
        app.MapGet("/api/campaigns", async (long? reservationId, HttpContext context, FlightAiDbContext db, CampaignService campaigns, CancellationToken ct) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Results.Unauthorized();
            context.Response.Headers.CacheControl = "no-store";
            var campaign = await campaigns.ForUser(userId, ct);
            if (campaign is null) return Results.Ok(new { simulation = true, campaigns = Array.Empty<object>() });
            var next = await campaigns.NextAvailable(userId, campaign.Id, ct);
            decimal? discount = null;
            if (reservationId is not null)
            {
                var reservation = await db.Reservations.AsNoTracking().Where(r => r.Id == reservationId && r.ApplicationUserId == userId)
                    .Select(r => new { r.CabinClass, r.Stops, r.Price }).SingleOrDefaultAsync(ct);
                if (reservation is null) return Results.NotFound(new { error = "Rezervasyon bulunamadı." });
                var trips = new List<CampaignTrip> { new(reservation.CabinClass, reservation.Stops, reservation.Price) };
                var back = await db.ReservationLegs.AsNoTracking().Where(l => l.ReservationId == reservationId && l.Direction == 1)
                    .Select(l => new CampaignTrip(l.CabinClass, l.Stops, l.Price)).SingleOrDefaultAsync(ct);
                if (back is not null) trips.Add(back);
                discount = CampaignService.Discount(campaign, trips);
            }
            return Results.Ok(new { simulation = true, campaigns = new[] { new { campaign.Id, campaign.Name, campaign.Percent, available = next is null, nextAvailableAt = next, discountAmount = discount, applicable = discount is null || discount > 0 } } });
        }).RequireAuthorization();
    }
}
