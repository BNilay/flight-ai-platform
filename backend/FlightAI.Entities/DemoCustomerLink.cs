namespace FlightAI.Entities;

// Explicitly provisioned link, never created automatically for new accounts.
public sealed class DemoCustomerLink
{
    public required string ApplicationUserId { get; set; }
    public ApplicationUser ApplicationUser { get; set; } = null!;
    public required string SyntheticCustomerId { get; set; }
    public SyntheticCustomer SyntheticCustomer { get; set; } = null!;
}
