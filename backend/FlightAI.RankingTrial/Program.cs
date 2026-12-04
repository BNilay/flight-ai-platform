using System.Text.Json;
using FlightAI.Business;

var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
var cases = JsonSerializer.Deserialize<List<TrialCase>>(Console.In.ReadToEnd(), options)
    ?? throw new InvalidOperationException("Missing trial cases.");
Console.Write(JsonSerializer.Serialize(cases.Select(c => FlightRanker.Rank(c.Candidates, c.Profile)), options));

record TrialCase(List<FlightCandidate> Candidates, RankingProfile Profile);
