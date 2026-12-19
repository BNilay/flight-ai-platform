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
            var result = new List<object>();
            if (reservationId is not null)
            {
                var reservation = await db.Reservations.AsNoTracking().SingleOrDefaultAsync(r => r.Id == reservationId && r.ApplicationUserId == userId, ct);
                if (reservation is null) return Results.NotFound(new { error = "Rezervasyon bulunamadı." });
                var snapshots = await db.ReservationCampaigns.AsNoTracking().Where(c => c.ReservationId == reservationId).ToListAsync(ct);
                foreach (var c in snapshots)
                {
                    var next = await campaigns.NextAvailable(userId, c.CampaignId, ct);
                    result.Add(new { id = c.CampaignId, c.Name, c.Percent, available = next is null, nextAvailableAt = next, discountAmount = (decimal?)c.DiscountAmount, applicable = c.DiscountAmount > 0 });
                }
            }
            else
            {
                var segment = await campaigns.SegmentForUser(userId, ct);
                var definitions = await db.CampaignDefinitions.AsNoTracking().Where(c => c.Active && c.Segment == segment).ToListAsync(ct);
                foreach (var c in definitions)
                {
                    var next = await campaigns.NextAvailable(userId, c.Id, ct);
                    result.Add(new { c.Id, c.Name, c.Percent, available = next is null, nextAvailableAt = next, discountAmount = (decimal?)null, applicable = true });
                }
            }
            return Results.Ok(new { simulation = true, campaigns = result });
        }).RequireAuthorization();
    }
}
