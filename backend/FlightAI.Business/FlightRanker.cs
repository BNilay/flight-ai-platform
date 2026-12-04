namespace FlightAI.Business;

public record FlightCandidate(string OfferId, double Price, double Duration, string Class, string Airline);
public record RankingProfile(int HistoryCount, double MeanPrice, double EconomyShare, Dictionary<string, double>? CarrierShares);
public record RankedFlight(string OfferId, double RankingScore);

// Technical trial: callers must filter candidates and restrict profile history before ranking.
public static class FlightRanker
{
    public static IReadOnlyList<RankedFlight> Rank(IReadOnlyList<FlightCandidate> candidates, RankingProfile profile)
    {
        if (candidates.Count == 0) return [];
        if (candidates.Any(c => string.IsNullOrEmpty(c.OfferId) || !double.IsFinite(c.Price) || c.Price <= 0 ||
                                !double.IsFinite(c.Duration) || c.Duration <= 0 || c.Class is not ("Economy" or "Business")) ||
            candidates.Select(c => c.OfferId).Distinct(StringComparer.Ordinal).Count() != candidates.Count)
            throw new ArgumentException("Invalid candidates.");
        if (profile.HistoryCount < 0 || (profile.HistoryCount > 0 &&
            (!double.IsFinite(profile.MeanPrice) || profile.MeanPrice <= 0 || !double.IsFinite(profile.EconomyShare) ||
             profile.EconomyShare is < 0 or > 1 || profile.CarrierShares is null ||
             profile.CarrierShares.Values.Any(v => !double.IsFinite(v) || v is < 0 or > 1))))
            throw new ArgumentException("Invalid profile.");

        var prices = Scores(candidates.Select(c => c.Price).ToArray());
        var durations = Scores(candidates.Select(c => c.Duration).ToArray());
        return candidates.Select((c, i) => new
        {
            Candidate = c,
            Score = profile.HistoryCount == 0 ? prices[i] :
                .25 * prices[i] + .15 * durations[i] +
                .15 * (1 / (1 + Math.Abs(c.Price - profile.MeanPrice) / profile.MeanPrice)) +
                .20 * (c.Class == "Economy" ? profile.EconomyShare : 1 - profile.EconomyShare) +
                .10 * profile.CarrierShares!.GetValueOrDefault(c.Airline, 0)
        }).OrderByDescending(x => x.Score).ThenBy(x => x.Candidate.Price)
          .ThenBy(x => x.Candidate.OfferId, StringComparer.Ordinal)
          .Select(x => new RankedFlight(x.Candidate.OfferId, x.Score)).ToArray();
    }

    private static double[] Scores(double[] values)
    {
        if (values.Length == 1) return [1.0];
        var order = Enumerable.Range(0, values.Length).OrderBy(i => values[i]).ToArray();
        var result = new double[values.Length];
        for (var start = 0; start < order.Length;)
        {
            var end = start + 1;
            while (end < order.Length && values[order[end]] == values[order[start]]) end++;
            var averageRank = ((start + 1) + end) / 2.0;
            for (var i = start; i < end; i++) result[order[i]] = 1 - (averageRank - 1) / (values.Length - 1);
            start = end;
        }
        return result;
    }
}
