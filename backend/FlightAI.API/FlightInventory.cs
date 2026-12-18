using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FlightAI.Entities;

namespace FlightAI.API;

// Data-set offers with these same fields share simulated capacity and seats.
public sealed record FlightInventory(DateOnly Date, string Airline, string FlightCode, string Origin,
    string Destination, string Cabin)
{
    public static FlightInventory From(DemoFlight flight) => new(flight.DepartureDate,
        flight.FlightOffer.Airline, flight.FlightOffer.FlightCode, flight.FlightOffer.OriginCity,
        flight.FlightOffer.DestinationCity, flight.FlightOffer.CabinClass);

    public long LockKey()
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(this)));
        return BinaryPrimitives.ReadInt64BigEndian(bytes);
    }

    public static long UserLockKey(string userId) => BinaryPrimitives.ReadInt64BigEndian(
        SHA256.HashData(Encoding.UTF8.GetBytes("campaign-user:" + userId)));
}
