using System.Security.Claims;
using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.API;

public static class DiscoveryEndpoints
{
    private sealed record Route(string Origin, string Destination);
    private sealed record Rule(Route Antecedent, Route Consequent, double Confidence, double Support);
    private sealed record DiscoveryModel(Rule[] Rules, Route[] Popular);
    private static readonly SemaphoreSlim ModelLock = new(1, 1);
    private static DiscoveryModel? _model;
    private static readonly DateOnly TrainingCutoff = new(2025, 8, 29);

    public static void MapDiscoveryEndpoints(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;
        app.MapGet("/api/reservations/{id:long}/discovery", async (long id, HttpContext context,
            FlightAiDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Results.Unauthorized();
            context.Response.Headers.CacheControl = "no-store";
            var reservation = await db.Reservations.AsNoTracking().SingleOrDefaultAsync(
                r => r.Id == id && r.ApplicationUserId == userId, cancellationToken);
            if (reservation is null) return Results.NotFound(new { error = "Rezervasyon bulunamadı." });
            if (reservation.Status != ReservationStatus.Confirmed || reservation.ConfirmedAt is null)
                return Results.Conflict(new { error = "Öneri için rezervasyon onaylanmış olmalıdır." });

            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
            var synthetic = await (from link in db.DemoCustomerLinks.AsNoTracking()
                join purchase in db.SyntheticPurchases.AsNoTracking() on link.SyntheticCustomerId equals purchase.SyntheticCustomerId
                where link.ApplicationUserId == userId && purchase.PurchaseDate <= today
                select new { purchase.OriginCity, purchase.DestinationCity }).ToListAsync(cancellationToken);
            var bookings = await db.Reservations.AsNoTracking()
                .Where(r => r.ApplicationUserId == userId && r.Status == ReservationStatus.Confirmed && r.ConfirmedAt != null && r.ConfirmedAt <= DateTimeOffset.UtcNow)
                .Select(r => new { r.OriginCity, r.DestinationCity }).ToListAsync(cancellationToken);
            var seen = synthetic.Concat(bookings).Select(r => new Route(r.OriginCity, r.DestinationCity)).ToHashSet();
            var model = await GetModel(db, cancellationToken);
            var candidates = model.Rules.Where(r => seen.Contains(r.Antecedent) && !seen.Contains(r.Consequent))
                .GroupBy(r => r.Consequent)
                .Select(g => g.OrderByDescending(r => r.Confidence).ThenByDescending(r => r.Support).First())
                .OrderByDescending(r => r.Confidence).ThenByDescending(r => r.Support)
                .ThenBy(r => r.Consequent.Origin, StringComparer.Ordinal).ThenBy(r => r.Consequent.Destination, StringComparer.Ordinal)
                .Take(3).Select(r => (Route: r.Consequent, Source: "apriori")).ToList();
            foreach (var route in model.Popular)
            {
                if (candidates.Count == 3) break;
                if (!seen.Contains(route) && candidates.All(c => c.Route != route)) candidates.Add((route, "popular"));
            }
            return Results.Ok(new { simulation = true, reservationId = id, trainingCutoff = TrainingCutoff,
                recommendations = candidates.Select(c => new { origin = c.Route.Origin, destination = c.Route.Destination, source = c.Source }) });
        }).RequireAuthorization().WithSummary("Onaylanan rezervasyondan sonra yeni rotalar keşfeder")
          .WithDescription("Kullanıcının satın aldığı rotalar dışlanır; Apriori kuralları ve gerekirse eğitim dönemi popüler rotaları kullanılır. Uçuş müsaitliği garanti edilmez.");
    }

    private static async Task<DiscoveryModel> GetModel(FlightAiDbContext db, CancellationToken cancellationToken)
    {
        await ModelLock.WaitAsync(cancellationToken);
        try
        {
            if (_model is not null) return _model;
            var rows = await db.SyntheticPurchases.AsNoTracking().Where(p => p.PurchaseDate < TrainingCutoff)
                .Select(p => new { p.SyntheticCustomerId, p.OriginCity, p.DestinationCity }).Distinct().ToListAsync(cancellationToken);
            var baskets = rows.GroupBy(p => p.SyntheticCustomerId)
                .Select(g => g.Select(p => new Route(p.OriginCity, p.DestinationCity)).Distinct()
                    .OrderBy(r => r.Origin, StringComparer.Ordinal).ThenBy(r => r.Destination, StringComparer.Ordinal).ToArray()).ToArray();
            if (baskets.Length == 0) throw new InvalidOperationException("Apriori eğitim verisi bulunamadı.");
            var singles = new Dictionary<Route, int>();
            var pairs = new Dictionary<(Route Left, Route Right), int>();
            foreach (var basket in baskets)
            {
                foreach (var route in basket) singles[route] = singles.GetValueOrDefault(route) + 1;
                for (var i = 0; i < basket.Length; i++)
                    for (var j = i + 1; j < basket.Length; j++)
                    {
                        var key = (basket[i], basket[j]);
                        pairs[key] = pairs.GetValueOrDefault(key) + 1;
                    }
            }
            var rules = new List<Rule>();
            foreach (var (pair, count) in pairs)
            {
                var support = (double)count / baskets.Length;
                if (support < 0.002) continue;
                rules.Add(new Rule(pair.Left, pair.Right, (double)count / singles[pair.Left], support));
                rules.Add(new Rule(pair.Right, pair.Left, (double)count / singles[pair.Right], support));
            }
            var popular = singles.OrderByDescending(p => p.Value).ThenBy(p => p.Key.Origin, StringComparer.Ordinal)
                .ThenBy(p => p.Key.Destination, StringComparer.Ordinal).Select(p => p.Key).ToArray();
            return _model = new DiscoveryModel(rules.ToArray(), popular);
        }
        finally { ModelLock.Release(); }
    }
}
