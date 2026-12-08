using System.Globalization;
using System.Xml.Linq;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;
using FlightAI.DataAccess;
using Microsoft.EntityFrameworkCore;

// Run from the repository root. --check-next-day rolls back the simulated refresh.
if (args.Length > 1 || (args.Length == 1 && args[0] != "--check-next-day"))
    throw new ArgumentException("Usage: dotnet run --project backend/FlightAI.Calendar [-- --check-next-day]");
var checkNextDay = args.Length == 1;
var root = Directory.GetCurrentDirectory();
var secretsId = XDocument.Load(Path.Combine(root, "backend/FlightAI.API/FlightAI.API.csproj"))
    .Descendants("UserSecretsId").Single().Value;
var config = new ConfigurationBuilder().AddUserSecrets(secretsId).AddEnvironmentVariables().Build();
var connectionString = config.GetConnectionString("FlightAI") ?? throw new InvalidOperationException("Connection string missing.");
var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
var referenceDate = checkNextDay ? today.AddDays(1) : today;
await using var connection = new NpgsqlConnection(connectionString);
await connection.OpenAsync();
await using var transaction = await connection.BeginTransactionAsync();
async Task<long> Count(string sql)
{
    await using var command = new NpgsqlCommand(sql, connection, transaction);
    command.Parameters.AddWithValue("today", NpgsqlDbType.Date, referenceDate);
    return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
}
var offers = await Count("SELECT count(*) FROM \"FlightOffers\" WHERE \"DaysLeft\" BETWEEN 1 AND 49");
if (offers == 0) throw new InvalidOperationException("No offers found for the calendar.");
var options = new DbContextOptionsBuilder<FlightAiDbContext>().UseNpgsql(connection).Options;
await using var db = new FlightAiDbContext(options);
await db.Database.UseTransactionAsync(transaction);
var added = await DemoCalendar.RefreshAsync(db, referenceDate);
var matched = await Count("""
    SELECT count(*) FROM "FlightOffers" o
    JOIN "DemoFlights" f ON f."FlightOfferId" = o."Id" AND f."DepartureDate" = @today + o."DaysLeft"
    WHERE o."DaysLeft" BETWEEN 1 AND 49
    """);
if (matched != offers) throw new InvalidOperationException("Calendar does not contain all expected offer/date pairs.");
if (checkNextDay) await transaction.RollbackAsync();
else await transaction.CommitAsync();
Console.WriteLine($"Istanbul reference date: {referenceDate:yyyy-MM-dd}; range: {referenceDate.AddDays(1):yyyy-MM-dd} to {referenceDate.AddDays(49):yyyy-MM-dd}.");
Console.WriteLine($"Expected and matched: {matched}; added: {added}. " + (checkNextDay ? "Next-day check rolled back." : "Refresh committed."));
