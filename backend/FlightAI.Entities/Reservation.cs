namespace FlightAI.Entities;

public enum ReservationStatus
{
    Pending,
    Confirmed,
    Expired
}

// A simulated reservation; it does not represent a real ticket or payment.
public sealed class Reservation
{
    public long Id { get; set; }
    public required string ApplicationUserId { get; set; }
    public ApplicationUser ApplicationUser { get; set; } = null!;
    public long DemoFlightId { get; set; }
    public DemoFlight DemoFlight { get; set; } = null!;
    public ReservationStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }

    // Nullable for reservations created before passenger details were collected.
    public string? PassengerFirstName { get; set; }
    public string? PassengerLastName { get; set; }
    public DateOnly? PassengerBirthDate { get; set; }
    public string? PassengerGender { get; set; }
    public string? PassengerPhone { get; set; }
    public string? ContactEmail { get; set; }
    // Nullable for reservations created before simulated baggage was introduced.
    public int? ExtraBaggageKg { get; set; }
    public decimal? BaggageFee { get; set; }
    public string? SeatNumber { get; set; }
    public decimal? SeatFee { get; set; }
    public string? CampaignId { get; set; }
    public decimal DiscountAmount { get; set; }

    // Snapshot of what was shown when the pending reservation was created.
    public decimal Price { get; set; }
    public required string Currency { get; set; }
    public required string Airline { get; set; }
    public required string FlightCode { get; set; }
    public required string OriginCity { get; set; }
    public required string DestinationCity { get; set; }
    public DateOnly DepartureDate { get; set; }
    public required string DepartureCategory { get; set; }
    public required string ArrivalCategory { get; set; }
    public required string CabinClass { get; set; }
    public required string Stops { get; set; }
    public double DurationHours { get; set; }
}
