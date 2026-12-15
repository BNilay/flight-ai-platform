using System.Security.Claims;
using FlightAI.DataAccess;

namespace FlightAI.API;

public static class RankingProfileEndpoints
{
    public static void MapRankingProfileEndpoints(this WebApplication app)
    {
        app.MapGet("/api/ranking-profile", async (HttpContext context, RankingProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Results.Unauthorized();
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
            var profile = await profiles.BuildAsync(userId, today, cancellationToken);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { asOfDate = today, profile.HistoryCount, profile.MeanPrice,
                profile.EconomyShare, profile.CarrierShares });
        }).RequireAuthorization()
          .WithSummary("Giriş yapan kullanıcının uçuş sıralama profilini gösterir")
          .WithDescription("Bağlı sentetik geçmiş ve kullanıcının onaylı rezervasyonları, İstanbul tarihine göre yalnızca bugünden önceyse kullanılır.");
    }
}
