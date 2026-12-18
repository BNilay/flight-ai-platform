using Microsoft.AspNetCore.Identity;

namespace FlightAI.Entities;

// Identity credentials and authentication are added in Sprint 4.
public sealed class ApplicationUser : IdentityUser
{
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    // Only meaningful while the user has the AirlineManager role.
    public string? ManagedAirline { get; set; }
    public DemoCustomerLink? DemoCustomerLink { get; set; }
}
