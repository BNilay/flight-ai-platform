namespace FlightAI.Entities;

public sealed class CampaignDefinition
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public int Segment { get; set; }
    public int Percent { get; set; }
    public required string Condition { get; set; }
    public string? Airline { get; set; }
    public bool Active { get; set; }
}
