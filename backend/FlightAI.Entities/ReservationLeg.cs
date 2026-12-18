namespace FlightAI.Entities;

// A snapshot of one direction of a simulated journey.
public sealed class ReservationLeg
{
    public long Id { get; set; }
    public long ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int Direction { get; set; } // 0 = outbound, 1 = return
    public long DemoFlightId { get; set; }
    public DemoFlight DemoFlight { get; set; } = null!;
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
    public int? ExtraBaggageKg { get; set; }
    public decimal? BaggageFee { get; set; }
    public string? SeatNumber { get; set; }
    public decimal? SeatFee { get; set; }
}
