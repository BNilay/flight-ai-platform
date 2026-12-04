namespace FlightAI.Entities;

// Historical simulation data, separate from application reservations.
public sealed class SyntheticPurchase
{
    public required string Id { get; set; }
    public required string SyntheticCustomerId { get; set; }
    public SyntheticCustomer SyntheticCustomer { get; set; } = null!;
    public required string FlightOfferId { get; set; }
    public FlightOffer FlightOffer { get; set; } = null!;
    public DateOnly PurchaseDate { get; set; }
    public DateOnly FlightDate { get; set; }
    public required string OriginCity { get; set; }
    public required string DestinationCity { get; set; }
    public required string Airline { get; set; }
    public required string FlightCode { get; set; }
    public required string CabinClass { get; set; }
    public required string Stops { get; set; }
    public required string DepartureCategory { get; set; }
    public required string ArrivalCategory { get; set; }
    public double DurationHours { get; set; }
    public decimal PriceAtPurchase { get; set; }
}
