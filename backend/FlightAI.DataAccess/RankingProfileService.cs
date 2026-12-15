using FlightAI.Business;
using FlightAI.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.DataAccess;

/// <summary>Builds a ranking profile from history strictly before an Istanbul calendar date.</summary>
public sealed class RankingProfileService(FlightAiDbContext db)
{
    public async Task<RankingProfile> BuildAsync(string userId, DateOnly searchDate, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        var localMidnight = searchDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var cutoff = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localMidnight, zone));

        var synthetic = await (from link in db.DemoCustomerLinks.AsNoTracking()
            join purchase in db.SyntheticPurchases.AsNoTracking()
                on link.SyntheticCustomerId equals purchase.SyntheticCustomerId
            where link.ApplicationUserId == userId && purchase.PurchaseDate < searchDate
            select new HistoryItem(purchase.PriceAtPurchase, purchase.CabinClass, purchase.Airline))
            .ToListAsync(cancellationToken);
        var reservations = await db.Reservations.AsNoTracking()
            .Where(r => r.ApplicationUserId == userId && r.Status == ReservationStatus.Confirmed &&
                        r.ConfirmedAt != null && r.ConfirmedAt < cutoff)
            .Select(r => new HistoryItem(r.Price, r.CabinClass, r.Airline))
            .ToListAsync(cancellationToken);

        var history = synthetic.Concat(reservations).ToArray();
        if (history.Length == 0) return new RankingProfile(0, 0, 0, new Dictionary<string, double>(StringComparer.Ordinal));
        if (history.Any(h => h.Price <= 0 || h.CabinClass is not ("Economy" or "Business") || string.IsNullOrWhiteSpace(h.Airline)))
            throw new InvalidDataException("Ranking history contains an invalid price, cabin class or airline.");

        return new RankingProfile(history.Length, (double)history.Average(h => h.Price),
            (double)history.Count(h => h.CabinClass == "Economy") / history.Length,
            history.GroupBy(h => h.Airline, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => (double)g.Count() / history.Length, StringComparer.Ordinal));
    }

    private sealed record HistoryItem(decimal Price, string CabinClass, string Airline);
}
