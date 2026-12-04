namespace FlightAI.Entities;

// A simulated occurrence of an offer on a chosen departure date.
public sealed class DemoFlight
{
    public long Id { get; set; }
    public required string FlightOfferId { get; set; }
    public FlightOffer FlightOffer { get; set; } = null!;
    public DateOnly DepartureDate { get; set; }
}
