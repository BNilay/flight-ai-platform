using System.Xml.Linq;
using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

// Local maintenance tool. It only grants roles to existing accounts.
var check = args.LastOrDefault() == "--check";
var input = check ? args[..^1] : args;
if (input.Length < 2 || input.Length > 3 || input[1] is not ("general" or "airline" or "customer") || (input[1] == "airline") != (input.Length == 3))
    throw new ArgumentException("Kullanım: dotnet run --project backend/FlightAI.AdminTool -- <e-posta> general|customer [--check] veya <e-posta> airline <havayolu> [--check]");
var secretId = XDocument.Load(Path.Combine(Directory.GetCurrentDirectory(), "backend/FlightAI.API/FlightAI.API.csproj")).Descendants("UserSecretsId").Single().Value;
var config = new ConfigurationBuilder().AddUserSecrets(secretId).AddEnvironmentVariables().Build();
var connectionString = config.GetConnectionString("FlightAI") ?? throw new InvalidOperationException("Veritabanı bağlantısı bulunamadı.");
if (new NpgsqlConnectionStringBuilder(connectionString).Host is not ("localhost" or "127.0.0.1" or "::1"))
    throw new InvalidOperationException("Bu araç yalnızca yerel PostgreSQL sunucusuna bağlanabilir.");
var services = new ServiceCollection();
services.AddLogging();
services.AddDbContext<FlightAiDbContext>(options => options.UseNpgsql(connectionString));
services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<FlightAiDbContext>();
await using var provider = services.BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<FlightAiDbContext>();
var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
await using var transaction = await db.Database.BeginTransactionAsync();
var user = await users.FindByEmailAsync(input[0].Trim()) ?? throw new InvalidOperationException("Hesap bulunamadı; önce normal kayıt oluşturun.");
var airline = input.Length == 3 ? input[2].Trim() : null;
if (airline is not null && !await db.FlightOffers.AnyAsync(f => f.Airline == airline))
    throw new InvalidOperationException("Havayolu bulunamadı; adı veri setindeki biçimiyle girin.");
foreach (var role in new[] { AccessRoles.GeneralAdmin, AccessRoles.AirlineManager })
    if (!await roles.RoleExistsAsync(role)) Ensure(await roles.CreateAsync(new IdentityRole(role)));
var existing = (await users.GetRolesAsync(user)).Where(r => r is AccessRoles.GeneralAdmin or AccessRoles.AirlineManager).ToArray();
if (existing.Length > 0) Ensure(await users.RemoveFromRolesAsync(user, existing));
user.ManagedAirline = airline;
Ensure(await users.UpdateAsync(user));
if (input[1] != "customer") Ensure(await users.AddToRoleAsync(user, input[1] == "general" ? AccessRoles.GeneralAdmin : AccessRoles.AirlineManager));
Ensure(await users.UpdateSecurityStampAsync(user));
if (check) await transaction.RollbackAsync(); else await transaction.CommitAsync();
Console.WriteLine(check ? "Kontrol başarılı; değişiklik kaydedilmedi." : "Yetki güncellendi; kullanıcının yeniden giriş yapması gerekir.");

static void Ensure(IdentityResult result)
{
    if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
}
