namespace FlightAI.Entities;

public static class AccessRoles
{
    public const string GeneralAdmin = "GeneralAdmin";
    public const string AirlineManager = "AirlineManager";
    // Accounts without a management role are ordinary customers.
    public const string Customer = "Customer";
}
