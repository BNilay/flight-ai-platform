using System.Text.Json;
using FlightAI.Business;

var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
try
{
    var cases = JsonSerializer.Deserialize<List<TrialCase>>(Console.In.ReadToEnd(), options)
        ?? throw new InvalidOperationException("Missing trial cases.");
    Console.Write(JsonSerializer.Serialize(cases.Select(c => FlightRanker.Rank(c.Candidates, c.Profile)), options));
}
catch (Exception exception) when (exception is ArgumentException or JsonException or InvalidOperationException)
{
    Console.Error.WriteLine($"Test input rejected: {exception.Message}");
    Environment.ExitCode = 1;
}

record TrialCase(List<FlightCandidate> Candidates, RankingProfile Profile);
