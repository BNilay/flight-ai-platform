using System.Globalization;
using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualBasic.FileIO;
using Npgsql;
using NpgsqlTypes;

var root = Directory.GetCurrentDirectory();
var customerPath = Path.Combine(root, "data/processed/customer_simulation/full_customers.csv");
var purchasePath = Path.Combine(root, "data/processed/customer_simulation/full_purchase_history.csv");
var offerPath = Path.Combine(root, "data/processed/flight_booking_extended.csv");
var paths = new[] { customerPath, purchasePath, offerPath };
string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)); }
var hashes = paths.Select(Hash).ToArray();
var secretsId = XDocument.Load(Path.Combine(root, "backend/FlightAI.API/FlightAI.API.csproj"))
    .Descendants("UserSecretsId").Single().Value;
var config = new ConfigurationBuilder().AddUserSecrets(secretsId).AddEnvironmentVariables().Build();
var connectionString = config.GetConnectionString("FlightAI") ?? throw new InvalidOperationException("Connection string missing.");
await using var connection = new NpgsqlConnection(connectionString);
await connection.OpenAsync();
await using var transaction = await connection.BeginTransactionAsync();
async Task<long> Scalar(string sql)
{
    await using var command = new NpgsqlCommand(sql, connection, transaction);
    return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
}
async Task Execute(string sql)
{
    await using var command = new NpgsqlCommand(sql, connection, transaction);
    await command.ExecuteNonQueryAsync();
}
await Execute("CREATE TEMP TABLE customer_import (LIKE \"SyntheticCustomers\") ON COMMIT DROP");
await Execute("CREATE TEMP TABLE purchase_import (LIKE \"SyntheticPurchases\") ON COMMIT DROP");

var customerColumns = new[] { "Id", "HomeCity", "ProfileCreatedDate" };
var purchaseColumns = new[] { "Id", "SyntheticCustomerId", "FlightOfferId", "PurchaseDate", "FlightDate", "OriginCity", "DestinationCity", "Airline", "FlightCode", "CabinClass", "Stops", "DepartureCategory", "ArrivalCategory", "DurationHours", "PriceAtPurchase" };
string Names(string[] columns) => string.Join(", ", columns.Select(c => $"\"{c}\""));
async Task<int> Load(string path, string table, string[] columns, Func<Func<string, string>, object[]> values)
{
    using var csv = new TextFieldParser(path) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true };
    csv.SetDelimiters(",");
    var headers = csv.ReadFields() ?? throw new InvalidDataException("CSV header missing.");
    var indexes = headers.Select((name, i) => (name, i)).ToDictionary(x => x.name, x => x.i);
    var count = 0;
    await using var copy = await connection.BeginBinaryImportAsync($"COPY {table} ({Names(columns)}) FROM STDIN (FORMAT BINARY)");
    while (!csv.EndOfData)
    {
        var row = csv.ReadFields() ?? throw new InvalidDataException("Invalid CSV row.");
        if (row.Length != headers.Length) throw new InvalidDataException("Incorrect CSV column count.");
        string Get(string name) => row[indexes[name]];
        await copy.StartRowAsync();
        foreach (var value in values(Get))
        {
            switch (value)
            {
                case string s when !string.IsNullOrWhiteSpace(s): await copy.WriteAsync(s, NpgsqlDbType.Text); break;
                case DateOnly d: await copy.WriteAsync(d, NpgsqlDbType.Date); break;
                case double d: await copy.WriteAsync(d, NpgsqlDbType.Double); break;
                case decimal d: await copy.WriteAsync(d, NpgsqlDbType.Numeric); break;
                default: throw new InvalidDataException("Empty or invalid required field.");
            }
        }
        count++;
    }
    await copy.CompleteAsync();
    return count;
}
DateOnly Date(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
var customers = await Load(customerPath, "customer_import", customerColumns, g =>
    [g("customer_id"), g("home_city"), Date(g("profile_created_date"))]);
var purchases = await Load(purchasePath, "purchase_import", purchaseColumns, g =>
    [g("purchase_id"), g("customer_id"), g("offer_id"), Date(g("purchase_date")), Date(g("flight_date")),
     g("origin_city"), g("destination_city"), g("airline"), g("flight"), g("class"), g("stops"),
     g("departure_time"), g("arrival_time"), double.Parse(g("duration"), CultureInfo.InvariantCulture),
     decimal.Parse(g("price_at_purchase"), CultureInfo.InvariantCulture)]);
if (customers != 15000 || purchases != 91685) throw new InvalidDataException($"Unexpected source counts: {customers} customers, {purchases} purchases.");
foreach (var table in new[] { "customer_import", "purchase_import" })
    if (await Scalar($"SELECT count(*) - count(DISTINCT \"Id\") FROM {table}") != 0)
        throw new InvalidDataException($"Duplicate IDs in {table}.");
if (await Scalar("SELECT count(*) FROM purchase_import p LEFT JOIN customer_import c ON p.\"SyntheticCustomerId\" = c.\"Id\" WHERE c.\"Id\" IS NULL") != 0 ||
    await Scalar("SELECT count(*) FROM purchase_import p LEFT JOIN \"FlightOffers\" o ON p.\"FlightOfferId\" = o.\"Id\" WHERE o.\"Id\" IS NULL") != 0)
    throw new InvalidDataException("A purchase references a missing customer or offer.");

async Task<int> InsertAndVerify(string source, string target, string[] columns, int expected)
{
    var equal = string.Join(" AND ", columns.Select(c => $"s.\"{c}\" IS NOT DISTINCT FROM t.\"{c}\""));
    if (await Scalar($"SELECT count(*) FROM {source} s JOIN \"{target}\" t ON s.\"Id\" = t.\"Id\" WHERE NOT ({equal})") != 0)
        throw new InvalidDataException($"Existing {target} differs from source.");
    await using var command = new NpgsqlCommand($"INSERT INTO \"{target}\" ({Names(columns)}) SELECT {Names(columns)} FROM {source} ON CONFLICT (\"Id\") DO NOTHING", connection, transaction);
    var added = await command.ExecuteNonQueryAsync();
    if (await Scalar($"SELECT count(*) FROM {source} s JOIN \"{target}\" t ON s.\"Id\" = t.\"Id\" WHERE {equal}") != expected)
        throw new InvalidDataException($"Imported {target} does not match source.");
    return added;
}
var addedCustomers = await InsertAndVerify("customer_import", "SyntheticCustomers", customerColumns, customers);
var addedPurchases = await InsertAndVerify("purchase_import", "SyntheticPurchases", purchaseColumns, purchases);
var totalCustomers = await Scalar("SELECT count(*) FROM \"SyntheticCustomers\"");
var totalPurchases = await Scalar("SELECT count(*) FROM \"SyntheticPurchases\"");
if (!paths.Select(Hash).SequenceEqual(hashes)) throw new InvalidDataException("A source CSV changed during import.");
await transaction.CommitAsync();
Console.WriteLine($"Customers: source and matched {customers}, added {addedCustomers}, database total {totalCustomers}.");
Console.WriteLine($"Purchases: source and matched {purchases}, added {addedPurchases}, database total {totalPurchases}.");
Console.WriteLine("Customer and offer references verified; all three source CSV hashes unchanged.");
