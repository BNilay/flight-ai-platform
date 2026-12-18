using System.Text.Json;
using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.API;

public sealed record Campaign(string Id, string Name, int Percent, string Condition);
public sealed record CampaignTrip(string CabinClass, string Stops, decimal Price);

public sealed class CampaignService(FlightAiDbContext db)
{
    private sealed record Model(double[] Mean, double[] Scale, double[][] Centers);
    private sealed record History(string OriginCity, string DestinationCity, decimal Price, double Duration, string CabinClass, string Stops);
    private static readonly Model Parameters = JsonSerializer.Deserialize<Model>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "kmeans-model.json")),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidOperationException("K-Means modeli yüklenemedi.");
    private static readonly Campaign[] Campaigns = [
        new("economy10", "Ekonomi uçuşlarına özel %10 indirim", 10, "economy"),
        new("direct8", "Direkt uçuşlara özel %8 indirim", 8, "direct"),
        new("business10", "Business uçuşlarına özel %10 indirim", 10, "business"),
        new("frequent8", "Sık seyahat edenlere %8 indirim", 8, "all")
    ];

    public async Task<Campaign?> ForUser(string userId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
        var history = await (from link in db.DemoCustomerLinks.AsNoTracking()
            join p in db.SyntheticPurchases.AsNoTracking() on link.SyntheticCustomerId equals p.SyntheticCustomerId
            where link.ApplicationUserId == userId && p.PurchaseDate <= today
            select new History(p.OriginCity, p.DestinationCity, p.PriceAtPurchase, p.DurationHours, p.CabinClass, p.Stops)).ToListAsync(ct);
        var bookings = await db.Reservations.AsNoTracking().Where(r => r.ApplicationUserId == userId && r.Status == ReservationStatus.Confirmed)
            .Select(r => new History(r.OriginCity, r.DestinationCity, r.Price, r.DurationHours, r.CabinClass, r.Stops)).ToListAsync(ct);
        var returns = await db.ReservationLegs.AsNoTracking().Where(l => l.Direction == 1 && l.Reservation.ApplicationUserId == userId && l.Reservation.Status == ReservationStatus.Confirmed)
            .Select(l => new History(l.OriginCity, l.DestinationCity, l.Price, l.DurationHours, l.CabinClass, l.Stops)).ToListAsync(ct);
        history.AddRange(bookings);
        history.AddRange(returns);
        if (history.Count == 0) return null;
        var prices = history.Select(h => (double)h.Price).Order().ToArray();
        var median = prices.Length % 2 == 0 ? (prices[prices.Length / 2 - 1] + prices[prices.Length / 2]) / 2 : prices[prices.Length / 2];
        double[] values = [history.Count, history.Select(h => (h.OriginCity, h.DestinationCity)).Distinct().Count(), Math.Log(1 + median), history.Average(h => h.Duration), history.Average(h => h.CabinClass == "Business" ? 1d : 0d), history.Average(h => h.Stops == "zero" ? 1d : 0d)];
        var scaled = values.Select((v, i) => (v - Parameters.Mean[i]) / Parameters.Scale[i]).ToArray();
        var index = Parameters.Centers.Select((center, i) => new { i, distance = center.Select((v, j) => Math.Pow(v - scaled[j], 2)).Sum() }).OrderBy(x => x.distance).First().i;
        return Campaigns[index];
    }

    public async Task<DateTimeOffset?> NextAvailable(string userId, string campaignId, CancellationToken ct)
    {
        var last = await db.Reservations.AsNoTracking().Where(r => r.ApplicationUserId == userId && r.Status == ReservationStatus.Confirmed && r.CampaignId == campaignId && r.ConfirmedAt != null)
            .MaxAsync(r => r.ConfirmedAt, ct);
        var next = last?.AddDays(30);
        return next > DateTimeOffset.UtcNow ? next : null;
    }

    public static decimal Discount(Campaign campaign, IEnumerable<CampaignTrip> trips) => decimal.Round(
        trips.Where(t => campaign.Condition switch { "economy" => t.CabinClass == "Economy", "business" => t.CabinClass == "Business", "direct" => t.Stops == "zero", _ => true }).Sum(t => t.Price) * campaign.Percent / 100m,
        2, MidpointRounding.AwayFromZero);
}
