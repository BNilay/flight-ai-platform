using System.Xml.Linq;
using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Development tool: explicitly link one existing account to one existing synthetic customer.
if (args.Length is < 2 or > 3 || (args.Length == 3 && args[2] != "--check"))
    throw new ArgumentException("Kullanım: dotnet run --project backend/FlightAI.DemoLink -- <e-posta> <müşteri-id> [--check]");
var email = args[0].Trim();
var customerId = args[1].Trim();
if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(customerId))
    throw new ArgumentException("E-posta ve müşteri kimliği zorunludur.");
var root = Directory.GetCurrentDirectory();
var secretsId = XDocument.Load(Path.Combine(root, "backend/FlightAI.API/FlightAI.API.csproj"))
    .Descendants("UserSecretsId").Single().Value;
var config = new ConfigurationBuilder().AddUserSecrets(secretsId).AddEnvironmentVariables().Build();
var connectionString = config.GetConnectionString("FlightAI") ?? throw new InvalidOperationException("FlightAI bağlantısı bulunamadı.");
var connection = new NpgsqlConnectionStringBuilder(connectionString);
if (connection.Host is not ("localhost" or "127.0.0.1" or "::1"))
    throw new InvalidOperationException("Bu geliştirme aracı yalnızca yerel PostgreSQL sunucusuna bağlanabilir.");
var options = new DbContextOptionsBuilder<FlightAiDbContext>().UseNpgsql(connectionString).Options;
await using var db = new FlightAiDbContext(options);
await using var transaction = await db.Database.BeginTransactionAsync();
var normalizedEmail = new UpperInvariantLookupNormalizer().NormalizeEmail(email);
var user = await db.ApplicationUsers.SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail)
    ?? throw new InvalidOperationException("Bu e-posta için hesap bulunamadı. Önce demo hesabını oluşturun.");
if (!await db.SyntheticCustomers.AnyAsync(c => c.Id == customerId))
    throw new InvalidOperationException("Sentetik müşteri bulunamadı.");
var existing = await db.DemoCustomerLinks.SingleOrDefaultAsync(l => l.ApplicationUserId == user.Id);
if (existing is not null && existing.SyntheticCustomerId != customerId)
    throw new InvalidOperationException("Bu hesabın farklı bir sentetik müşteri bağlantısı var; mevcut bağlantı değiştirilmedi.");
if (existing is null)
{
    db.DemoCustomerLinks.Add(new DemoCustomerLink { ApplicationUserId = user.Id, SyntheticCustomerId = customerId });
    await db.SaveChangesAsync();
}
var purchases = await db.SyntheticPurchases.CountAsync(p => p.SyntheticCustomerId == customerId);
if (args.Length == 3)
{
    await transaction.RollbackAsync();
    Console.WriteLine($"Kontrol başarılı; değişiklik kaydedilmedi. Sentetik müşterinin satın alma sayısı: {purchases}.");
}
else
{
    await transaction.CommitAsync();
    Console.WriteLine(existing is null ? "Demo hesap bağlantısı oluşturuldu." : "Bu bağlantı zaten mevcut; değişiklik yapılmadı.");
    Console.WriteLine($"Sentetik müşterinin satın alma sayısı: {purchases}.");
}
