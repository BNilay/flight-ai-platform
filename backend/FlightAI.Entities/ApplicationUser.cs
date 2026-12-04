namespace FlightAI.Entities;

// Identity credentials and authentication are added in Sprint 4.
public sealed class ApplicationUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DemoCustomerLink? DemoCustomerLink { get; set; }
}
