using FlightAI.DataAccess;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("FlightAI")
    ?? throw new InvalidOperationException("FlightAI connection string is missing.");
builder.Services.AddDbContext<FlightAiDbContext>(options => options.UseNpgsql(connectionString));

var app = builder.Build();
app.MapGet("/health", async (FlightAiDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        await db.Database.CloseConnectionAsync();
        return Results.Ok(new { status = "healthy", database = "connected" });
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
        app.Logger.LogError(exception, "Database health check failed");
        return Results.Json(new { status = "unhealthy", database = "unavailable" }, statusCode: 503);
    }
});
app.Run();
