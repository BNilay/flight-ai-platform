using System.Globalization;
using System.Xml.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualBasic.FileIO;
using Npgsql;
using NpgsqlTypes;

// Run from the repository root. Import into a temporary table before touching stored offers.
var root = Directory.GetCurrentDirectory();
var secretsId = XDocument.Load(Path.Combine(root, "backend/FlightAI.API/FlightAI.API.csproj"))
    .Descendants("UserSecretsId").Single().Value;
var config = new ConfigurationBuilder().AddUserSecrets(secretsId).AddEnvironmentVariables().Build();
var connectionString = config.GetConnectionString("FlightAI") ?? throw new InvalidOperationException("Connection string missing.");
await using var connection = new NpgsqlConnection(connectionString);
await connection.OpenAsync();
await using var transaction = await connection.BeginTransactionAsync();
await using (var create = new NpgsqlCommand("CREATE TEMP TABLE offer_import (LIKE \"FlightOffers\" INCLUDING DEFAULTS) ON COMMIT DROP", connection, transaction))
    await create.ExecuteNonQueryAsync();

var columns = new[] { "Id", "DataSource", "Airline", "FlightCode", "OriginCity", "DestinationCity", "DepartureCategory", "ArrivalCategory", "Stops", "CabinClass", "DurationHours", "DaysLeft", "Price" };
var names = string.Join(", ", columns.Select(c => $"\"{c}\""));
var count = 0;
using (var csv = new TextFieldParser(Path.Combine(root, "data/processed/flight_booking_extended.csv")) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true })
{
    csv.SetDelimiters(",");
    var headers = csv.ReadFields() ?? throw new InvalidDataException("CSV header missing.");
    var indexes = headers.Select((name, i) => (name, i)).ToDictionary(x => x.name, x => x.i);
    await using var copy = await connection.BeginBinaryImportAsync($"COPY offer_import ({names}) FROM STDIN (FORMAT BINARY)");
    while (!csv.EndOfData)
    {
        var row = csv.ReadFields() ?? throw new InvalidDataException("Invalid CSV row.");
        string Get(string name) => row[indexes[name]];
        await copy.StartRowAsync();
        foreach (var value in new[] { Get("offer_id"), Get("data_source"), Get("airline"), Get("flight"), Get("source_city"), Get("destination_city"), Get("departure_time"), Get("arrival_time"), Get("stops"), Get("class") })
            await copy.WriteAsync(value, NpgsqlDbType.Text);
        await copy.WriteAsync(double.Parse(Get("duration"), CultureInfo.InvariantCulture), NpgsqlDbType.Double);
        await copy.WriteAsync(int.Parse(Get("days_left"), CultureInfo.InvariantCulture), NpgsqlDbType.Integer);
        await copy.WriteAsync(decimal.Parse(Get("price"), CultureInfo.InvariantCulture), NpgsqlDbType.Numeric);
        count++;
    }
    await copy.CompleteAsync();
}
if (count == 0) throw new InvalidDataException("No offers found.");
async Task<long> Scalar(string sql)
{
    await using var command = new NpgsqlCommand(sql, connection, transaction);
    return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
}
if (await Scalar("SELECT count(*) - count(DISTINCT \"Id\") FROM offer_import") != 0)
    throw new InvalidDataException("Duplicate source offer IDs.");
var equal = string.Join(" AND ", columns.Select(c => $"s.\"{c}\" IS NOT DISTINCT FROM t.\"{c}\""));
if (await Scalar($"SELECT count(*) FROM offer_import s JOIN \"FlightOffers\" t ON s.\"Id\" = t.\"Id\" WHERE NOT ({equal})") != 0)
    throw new InvalidDataException("An existing offer differs from the source; no records imported.");
await using var insert = new NpgsqlCommand($"INSERT INTO \"FlightOffers\" ({names}) SELECT {names} FROM offer_import ON CONFLICT (\"Id\") DO NOTHING", connection, transaction);
var added = await insert.ExecuteNonQueryAsync();
var matched = await Scalar($"SELECT count(*) FROM offer_import s JOIN \"FlightOffers\" t ON s.\"Id\" = t.\"Id\" WHERE {equal}");
if (matched != count) throw new InvalidDataException("Imported rows do not match source.");
var total = await Scalar("SELECT count(*) FROM \"FlightOffers\"");
var original = await Scalar("SELECT count(*) FROM offer_import WHERE \"DataSource\" = 'original'");
var synthetic = await Scalar("SELECT count(*) FROM offer_import WHERE \"DataSource\" = 'synthetic'");
await transaction.CommitAsync();
Console.WriteLine($"Source: {count}; original: {original}; synthetic: {synthetic}; added: {added}; matched: {matched}; total in database: {total}.");
await using var indexCheck = new NpgsqlCommand("SELECT count(*) FROM pg_indexes WHERE schemaname = current_schema() AND tablename = 'FlightOffers' AND indexname = 'IX_FlightOffers_OriginCity_DestinationCity_DaysLeft'", connection);
if (Convert.ToInt64(await indexCheck.ExecuteScalarAsync(), CultureInfo.InvariantCulture) != 1)
    throw new InvalidOperationException("Expected offer search index is missing.");
Console.WriteLine("Offer route and days-left index exists.");
