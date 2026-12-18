namespace FlightAI.API;

public static class SeatPlan
{
    public const int BusinessCapacity = 12;
    public const int EconomyCapacity = 102;

    public static int Capacity(string cabin) => cabin switch
    {
        "Business" => BusinessCapacity,
        "Economy" => EconomyCapacity,
        _ => 0
    };

    public static string[] Seats(string cabin) => cabin switch
    {
        "Business" => Enumerable.Range(1, 3).SelectMany(row => new[] { "A", "C", "D", "F" }.Select(col => $"{row}{col}")).ToArray(),
        "Economy" => Enumerable.Range(4, 17).SelectMany(row => new[] { "A", "B", "C", "D", "E", "F" }.Select(col => $"{row}{col}")).ToArray(),
        _ => []
    };

    public static decimal Fee(string seat, string cabin) => cabin == "Business" ? 0m : seat[^1] switch
    {
        'A' or 'F' => 500m, 'C' or 'D' => 350m, _ => 250m
    };
}
