namespace FlightAI.Entities;

// Source simulation identity; it is not a real account or login credential.
public sealed class SyntheticCustomer
{
    public required string Id { get; set; }
    public required string HomeCity { get; set; }
    public DateOnly ProfileCreatedDate { get; set; }
    public ICollection<DemoCustomerLink> DemoCustomerLinks { get; set; } = new List<DemoCustomerLink>();
}
