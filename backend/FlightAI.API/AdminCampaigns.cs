using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.API;

public sealed record AdminCampaignRequest(string? Name, int Segment, int Percent, string? Condition, string? Airline, bool Active);

public static class AdminCampaigns
{
    public static void MapAdminCampaigns(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin/campaigns").RequireAuthorization();
        group.MapGet("/", async (HttpContext context, UserManager<ApplicationUser> users, FlightAiDbContext db, CancellationToken ct) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            var general = await users.IsInRoleAsync(user, AccessRoles.GeneralAdmin);
            if (!general && (string.IsNullOrWhiteSpace(user.ManagedAirline) || !await users.IsInRoleAsync(user, AccessRoles.AirlineManager))) return Results.Forbid();
            context.Response.Headers.CacheControl = "no-store";
            var query = db.CampaignDefinitions.AsNoTracking().AsQueryable();
            if (!general) query = query.Where(c => c.Airline == user.ManagedAirline);
            return Results.Ok(await query.OrderBy(c => c.Name).ToListAsync(ct));
        });
        group.MapPost("/", async (AdminCampaignRequest request, [FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken,
            HttpContext context, IAntiforgery antiforgery, UserManager<ApplicationUser> users, FlightAiDbContext db, CancellationToken ct) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            var general = await users.IsInRoleAsync(user, AccessRoles.GeneralAdmin);
            if (!general && (string.IsNullOrWhiteSpace(user.ManagedAirline) || !await users.IsInRoleAsync(user, AccessRoles.AirlineManager))) return Results.Forbid();
            var airline = general ? (string.IsNullOrWhiteSpace(request.Airline) ? null : request.Airline.Trim()) : user.ManagedAirline;
            if (!Valid(request, airline)) return Results.BadRequest(new { error = "Kampanya bilgilerini kontrol edin." });
            if (airline is not null && !await db.FlightOffers.AsNoTracking().AnyAsync(f => f.Airline == airline, ct))
                return Results.BadRequest(new { error = "Havayolu veri kümesinde bulunamadı; adını kontrol edin." });
            var campaign = new CampaignDefinition { Id = Guid.NewGuid().ToString("N"), Name = request.Name!.Trim(), Segment = request.Segment,
                Percent = request.Percent, Condition = request.Condition!, Airline = airline, Active = request.Active };
            db.CampaignDefinitions.Add(campaign);
            await db.SaveChangesAsync(ct);
            return Results.Ok(campaign);
        });
        group.MapPut("/{id}", async (string id, AdminCampaignRequest request, [FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken,
            HttpContext context, IAntiforgery antiforgery, UserManager<ApplicationUser> users, FlightAiDbContext db, CancellationToken ct) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            var general = await users.IsInRoleAsync(user, AccessRoles.GeneralAdmin);
            if (!general && (string.IsNullOrWhiteSpace(user.ManagedAirline) || !await users.IsInRoleAsync(user, AccessRoles.AirlineManager))) return Results.Forbid();
            var campaign = await db.CampaignDefinitions.SingleOrDefaultAsync(c => c.Id == id, ct);
            if (campaign is null || (!general && campaign.Airline != user.ManagedAirline)) return Results.NotFound();
            // Scope is immutable: a manager cannot transfer or turn an airline campaign into a global one.
            if (!Valid(request, campaign.Airline)) return Results.BadRequest(new { error = "Kampanya bilgilerini kontrol edin." });
            campaign.Name = request.Name!.Trim(); campaign.Percent = request.Percent; campaign.Segment = request.Segment;
            campaign.Condition = request.Condition!; campaign.Active = request.Active;
            await db.SaveChangesAsync(ct);
            return Results.Ok(campaign);
        });
    }

    private static bool Valid(AdminCampaignRequest request, string? airline) =>
        !string.IsNullOrWhiteSpace(request.Name) && request.Name.Trim().Length <= 200 && request.Segment is >= 0 and <= 3 &&
        request.Percent is >= 1 and <= 100 && request.Condition is ("all" or "economy" or "business" or "direct") && (airline is null || airline.Length <= 100);
}
