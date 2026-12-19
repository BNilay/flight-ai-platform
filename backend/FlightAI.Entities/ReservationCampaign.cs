namespace FlightAI.Entities;

public sealed class ReservationCampaign
{
    public long ReservationId { get; set; }
    public required string CampaignId { get; set; }
    public required string Name { get; set; }
    public int Percent { get; set; }
    public decimal DiscountAmount { get; set; }
}
