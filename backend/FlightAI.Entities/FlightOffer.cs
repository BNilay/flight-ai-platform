namespace FlightAI.Entities;

// A source or synthetic offer, not a dated flight or a real schedule.
public sealed class FlightOffer
{
    public required string Id { get; set; }
    public required string DataSource { get; set; }
    public required string Airline { get; set; }
    public required string FlightCode { get; set; }
    public required string OriginCity { get; set; }
    public required string DestinationCity { get; set; }
    public required string DepartureCategory { get; set; }
    public required string ArrivalCategory { get; set; }
    public required string Stops { get; set; }
    public required string CabinClass { get; set; }
    public double DurationHours { get; set; }
    public int DaysLeft { get; set; }
    public decimal Price { get; set; }
}
