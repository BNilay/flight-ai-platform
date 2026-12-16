using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json.Serialization;
using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.API;

public sealed record ModelHistory(
    [property: JsonPropertyName("purchase_date")] string PurchaseDate,
    [property: JsonPropertyName("route_key")] string RouteKey,
    [property: JsonPropertyName("origin_city")] string OriginCity,
    [property: JsonPropertyName("price_at_purchase")] decimal Price,
    [property: JsonPropertyName("class")] string CabinClass,
    [property: JsonPropertyName("stops")] string Stops);
public sealed record RouteResult(string Origin, string Destination);
public sealed record ModelResponse(string Method, RouteResult[] Recommendations);

public static class RouteRecommendationEndpoints
{
    public static void MapRouteRecommendationEndpoints(this WebApplication app)
    {
        // This first integration is intentionally local/development only.
        if (!app.Environment.IsDevelopment()) return;
        app.MapGet("/api/recommendations/routes", async (HttpContext context, FlightAiDbContext db,
            IHttpClientFactory clients, IConfiguration config, CancellationToken cancellationToken) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Results.Unauthorized();
            context.Response.Headers.CacheControl = "no-store";
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
            var cutoff = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), zone));
            var synthetic = await (from link in db.DemoCustomerLinks.AsNoTracking()
                join purchase in db.SyntheticPurchases.AsNoTracking() on link.SyntheticCustomerId equals purchase.SyntheticCustomerId
                where link.ApplicationUserId == userId && purchase.PurchaseDate < today
                select new { purchase.PurchaseDate, purchase.OriginCity, purchase.DestinationCity,
                    Price = purchase.PriceAtPurchase, purchase.CabinClass, purchase.Stops }).ToListAsync(cancellationToken);
            var bookings = await db.Reservations.AsNoTracking()
                .Where(r => r.ApplicationUserId == userId && r.Status == ReservationStatus.Confirmed && r.ConfirmedAt != null && r.ConfirmedAt < cutoff)
                .Select(r => new { r.ConfirmedAt, r.OriginCity, r.DestinationCity, r.Price, r.CabinClass, r.Stops })
                .ToListAsync(cancellationToken);
            var history = synthetic.Select(p => new ModelHistory(p.PurchaseDate.ToString("yyyy-MM-dd"),
                $"{p.OriginCity} → {p.DestinationCity}", p.OriginCity, p.Price, p.CabinClass, p.Stops))
                .Concat(bookings.Select(r => new ModelHistory(
                    DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(r.ConfirmedAt!.Value, zone).DateTime).ToString("yyyy-MM-dd"),
                    $"{r.OriginCity} → {r.DestinationCity}", r.OriginCity, r.Price, r.CabinClass, r.Stops))).ToArray();
            if (history.Length == 0)
            {
                // Fixed cutoff matches the original RF comparison; future simulated data is excluded.
                var trainingCutoff = new DateOnly(2025, 8, 29);
                var popular = await db.SyntheticPurchases.AsNoTracking().Where(p => p.PurchaseDate < trainingCutoff)
                    .GroupBy(p => new { p.OriginCity, p.DestinationCity })
                    .Select(g => new { g.Key.OriginCity, g.Key.DestinationCity, Count = g.Count() })
                    .OrderByDescending(x => x.Count).ThenBy(x => x.OriginCity).ThenBy(x => x.DestinationCity)
                    .Take(3).ToListAsync(cancellationToken);
                return Results.Ok(new { simulation = true, method = "popular_routes", asOfDate = today,
                    recommendations = popular.Select(p => new { origin = p.OriginCity, destination = p.DestinationCity }) });
            }
            var token = config["RouteModel:Token"];
            if (string.IsNullOrEmpty(token) || token.Length < 32)
                return Results.Json(new { error = "Rota öneri servisi yapılandırılmamış." }, statusCode: 503);
            try
            {
                var client = clients.CreateClient("route-model");
                using var request = new HttpRequestMessage(HttpMethod.Post, "predict");
                request.Headers.Add("X-Model-Token", token);
                using var json = JsonContent.Create(new { snapshot_date = today.ToString("yyyy-MM-dd"), history });
                request.Content = new ByteArrayContent(await json.ReadAsByteArrayAsync(cancellationToken));
                request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
                using var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return Results.Json(new { error = "Rota öneri servisi isteği karşılayamadı." }, statusCode: 503);
                var result = await response.Content.ReadFromJsonAsync<ModelResponse>(cancellationToken: cancellationToken);
                if (result is null || result.Method != "random_forest" || result.Recommendations is null ||
                    result.Recommendations.Length > 3 || result.Recommendations.Any(r => r is null || string.IsNullOrWhiteSpace(r.Origin) || string.IsNullOrWhiteSpace(r.Destination)))
                    return Results.Json(new { error = "Rota öneri servisinin yanıtı geçersiz." }, statusCode: 503);
                return Results.Ok(new { simulation = true, method = "random_forest", asOfDate = today,
                    recommendations = result.Recommendations });
            }
            catch (Exception exception) when ((exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) && !cancellationToken.IsCancellationRequested)
            {
                return Results.Json(new { error = "Rota öneri servisine ulaşılamıyor." }, statusCode: 503);
            }
        }).RequireAuthorization().WithSummary("Kullanıcı için demo rota önerileri üretir")
          .WithDescription("Geçmişli kullanıcı için Random Forest, geçmişsiz kullanıcı için sabit eğitim dönemi popüler rotaları kullanılır. Öneri uçuş müsaitliği garantisi değildir.");
    }
}
