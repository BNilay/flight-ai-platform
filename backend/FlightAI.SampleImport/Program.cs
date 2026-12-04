using System.Globalization;
using System.Xml.Linq;
using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualBasic.FileIO;

// Run from the repository root. Reads CSV files only; inserts one deterministic sample.
var root = Directory.GetCurrentDirectory();
var secretsId = XDocument.Load(Path.Combine(root, "backend/FlightAI.API/FlightAI.API.csproj"))
    .Descendants("UserSecretsId").Single().Value;
var config = new ConfigurationBuilder().AddUserSecrets(secretsId)
    .AddEnvironmentVariables().Build();
var connection = config.GetConnectionString("FlightAI")
    ?? throw new InvalidOperationException("FlightAI connection string not configured.");
var options = new DbContextOptionsBuilder<FlightAiDbContext>().UseNpgsql(connection).Options;
await using var db = new FlightAiDbContext(options);
var customersPath = Path.Combine(root, "data/processed/customer_simulation/full_customers.csv");
var purchasesPath = Path.Combine(root, "data/processed/customer_simulation/full_purchase_history.csv");
var offersPath = Path.Combine(root, "data/processed/flight_booking_extended.csv");
var ids = new HashSet<string>(StringComparer.Ordinal) { "CUS-000001", "CUS-000002", "CUS-000003" };
var customers = Rows(customersPath).Where(r => ids.Contains(r["customer_id"]))
    .Select(r => new SyntheticCustomer { Id = r["customer_id"], HomeCity = r["home_city"], ProfileCreatedDate = DateOnly.ParseExact(r["profile_created_date"], "yyyy-MM-dd", CultureInfo.InvariantCulture) }).ToList();
var purchases = Rows(purchasesPath).Where(r => ids.Contains(r["customer_id"]))
    .Select(r => new SyntheticPurchase
    {
        Id = r["purchase_id"], SyntheticCustomerId = r["customer_id"], FlightOfferId = r["offer_id"],
        PurchaseDate = DateOnly.ParseExact(r["purchase_date"], "yyyy-MM-dd", CultureInfo.InvariantCulture),
        FlightDate = DateOnly.ParseExact(r["flight_date"], "yyyy-MM-dd", CultureInfo.InvariantCulture),
        OriginCity = r["origin_city"], DestinationCity = r["destination_city"], Airline = r["airline"], FlightCode = r["flight"],
        CabinClass = r["class"], Stops = r["stops"], DepartureCategory = r["departure_time"], ArrivalCategory = r["arrival_time"],
        DurationHours = double.Parse(r["duration"], CultureInfo.InvariantCulture), PriceAtPurchase = decimal.Parse(r["price_at_purchase"], CultureInfo.InvariantCulture)
    }).ToList();
if (customers.Count != ids.Count || purchases.Count == 0) throw new InvalidDataException("Sample customers or purchases missing.");
var offerIds = purchases.Select(p => p.FlightOfferId).ToHashSet(StringComparer.Ordinal);
var offers = Rows(offersPath).Where(r => offerIds.Contains(r["offer_id"]))
    .Select(r => new FlightOffer
    {
        Id = r["offer_id"], DataSource = r["data_source"], Airline = r["airline"], FlightCode = r["flight"],
        OriginCity = r["source_city"], DestinationCity = r["destination_city"], DepartureCategory = r["departure_time"],
        ArrivalCategory = r["arrival_time"], Stops = r["stops"], CabinClass = r["class"],
        DurationHours = double.Parse(r["duration"], CultureInfo.InvariantCulture), DaysLeft = int.Parse(r["days_left"], CultureInfo.InvariantCulture),
        Price = decimal.Parse(r["price"], CultureInfo.InvariantCulture)
    }).ToList();
if (offers.Count != offerIds.Count) throw new InvalidDataException("A referenced offer is missing or duplicated.");

await using var transaction = await db.Database.BeginTransactionAsync();
var existingOffers = (await db.FlightOffers.Where(x => offerIds.Contains(x.Id)).Select(x => x.Id).ToListAsync()).ToHashSet();
var existingCustomers = (await db.SyntheticCustomers.Where(x => ids.Contains(x.Id)).Select(x => x.Id).ToListAsync()).ToHashSet();
var purchaseIds = purchases.Select(p => p.Id).ToArray();
var existingPurchases = (await db.SyntheticPurchases.Where(x => purchaseIds.Contains(x.Id)).Select(x => x.Id).ToListAsync()).ToHashSet();
db.FlightOffers.AddRange(offers.Where(x => !existingOffers.Contains(x.Id)));
db.SyntheticCustomers.AddRange(customers.Where(x => !existingCustomers.Contains(x.Id)));
db.SyntheticPurchases.AddRange(purchases.Where(x => !existingPurchases.Contains(x.Id)));
await db.SaveChangesAsync();
Verify(customers, await db.SyntheticCustomers.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync(), x => x.Id);
Verify(offers, await db.FlightOffers.AsNoTracking().Where(x => offerIds.Contains(x.Id)).ToListAsync(), x => x.Id);
Verify(purchases, await db.SyntheticPurchases.AsNoTracking().Where(x => purchaseIds.Contains(x.Id)).ToListAsync(), x => x.Id);
await transaction.CommitAsync();
Console.WriteLine($"Sample: {customers.Count} customers, {offers.Count} offers, {purchases.Count} purchases.");
Console.WriteLine($"Added: {customers.Count - existingCustomers.Count} customers, {offers.Count - existingOffers.Count} offers, {purchases.Count - existingPurchases.Count} purchases.");
Console.WriteLine("All imported scalar values match the source sample.");

static void Verify<T>(IEnumerable<T> expected, IEnumerable<T> actual, Func<T, string> id) where T : class
{
    var lookup = actual.ToDictionary(id, StringComparer.Ordinal);
    var fields = typeof(T).GetProperties().Where(p => p.PropertyType == typeof(string) || p.PropertyType.IsValueType).ToArray();
    foreach (var source in expected)
    {
        if (!lookup.TryGetValue(id(source), out var stored) || fields.Any(p => !Equals(p.GetValue(source), p.GetValue(stored))))
            throw new InvalidDataException($"Stored {typeof(T).Name} {id(source)} differs from the source.");
    }
}

static IEnumerable<Dictionary<string, string>> Rows(string path)
{
    using var parser = new TextFieldParser(path) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true };
    parser.SetDelimiters(",");
    var headers = parser.ReadFields() ?? throw new InvalidDataException($"Missing header: {path}");
    while (!parser.EndOfData)
    {
        var values = parser.ReadFields() ?? throw new InvalidDataException($"Invalid row: {path}");
        if (headers.Length != values.Length) throw new InvalidDataException($"Incorrect column count: {path}");
        yield return headers.Zip(values).ToDictionary(pair => pair.First, pair => pair.Second);
    }
}
