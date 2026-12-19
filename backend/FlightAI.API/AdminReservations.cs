using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.API;

public static class AdminReservations
{
    private sealed record Leg(int Direction, string Airline, string FlightCode, string OriginCity, string DestinationCity,
        DateOnly DepartureDate, string CabinClass, decimal Price, int? ExtraBaggageKg, decimal? BaggageFee, string? SeatNumber, decimal? SeatFee);

    public static void MapAdminReservations(this WebApplication app)
    {
        app.MapGet("/api/admin/reservations", async (DateOnly? date, string? status, string? flightCode, int? page,
            HttpContext context, UserManager<ApplicationUser> users, FlightAiDbContext db, CancellationToken ct) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            var general = await users.IsInRoleAsync(user, AccessRoles.GeneralAdmin);
            var airline = user.ManagedAirline;
            if (!general && (string.IsNullOrWhiteSpace(airline) || !await users.IsInRoleAsync(user, AccessRoles.AirlineManager))) return Results.Forbid();
            if (status is not (null or "pending" or "confirmed" or "expired")) return Results.BadRequest(new { error = "Geçersiz rezervasyon durumu." });
            if (flightCode?.Length > 50 || page is < 1 or > 10000) return Results.BadRequest(new { error = "Geçersiz filtre veya sayfa." });
            var code = flightCode?.Trim().ToUpperInvariant();
            var pageNumber = page ?? 1;
            const int pageSize = 20;
            var now = DateTimeOffset.UtcNow;
            var query = db.Reservations.AsNoTracking().Where(r =>
                ((general || r.Airline == airline) && (date == null || r.DepartureDate == date) && (string.IsNullOrEmpty(code) || r.FlightCode.ToUpper().Contains(code))) ||
                db.ReservationLegs.Any(l => l.ReservationId == r.Id && l.Direction == 1 && (general || l.Airline == airline) &&
                    (date == null || l.DepartureDate == date) && (string.IsNullOrEmpty(code) || l.FlightCode.ToUpper().Contains(code))));
            if (status == "confirmed") query = query.Where(r => r.Status == ReservationStatus.Confirmed);
            if (status == "pending") query = query.Where(r => r.Status == ReservationStatus.Pending && r.ExpiresAt > now);
            if (status == "expired") query = query.Where(r => r.Status == ReservationStatus.Expired || (r.Status == ReservationStatus.Pending && r.ExpiresAt <= now));
            var total = await query.CountAsync(ct);
            var rows = await query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id).Skip((pageNumber - 1) * pageSize).Take(pageSize)
                .Select(r => new { r.Id, r.Status, r.ExpiresAt, r.PassengerFirstName, r.PassengerLastName, r.Currency, r.DiscountAmount,
                    r.Airline, r.FlightCode, r.OriginCity, r.DestinationCity, r.DepartureDate, r.CabinClass, r.Price, r.ExtraBaggageKg, r.BaggageFee, r.SeatNumber, r.SeatFee }).ToListAsync(ct);
            var ids = rows.Select(r => r.Id).ToArray();
            var returns = await db.ReservationLegs.AsNoTracking().Where(l => ids.Contains(l.ReservationId) && l.Direction == 1 && (general || l.Airline == airline))
                .Select(l => new { l.ReservationId, Leg = new Leg(l.Direction, l.Airline, l.FlightCode, l.OriginCity, l.DestinationCity, l.DepartureDate, l.CabinClass, l.Price, l.ExtraBaggageKg, l.BaggageFee, l.SeatNumber, l.SeatFee) }).ToListAsync(ct);
            var output = rows.Select(r => {
                var legs = new List<Leg>();
                if (general || r.Airline == airline) legs.Add(new Leg(0, r.Airline, r.FlightCode, r.OriginCity, r.DestinationCity, r.DepartureDate, r.CabinClass, r.Price, r.ExtraBaggageKg, r.BaggageFee, r.SeatNumber, r.SeatFee));
                legs.AddRange(returns.Where(l => l.ReservationId == r.Id).Select(l => l.Leg));
                var totalPrice = legs.Sum(l => l.Price + (l.BaggageFee ?? 0) + (l.SeatFee ?? 0)) - r.DiscountAmount;
                var currentStatus = r.Status == ReservationStatus.Confirmed ? "confirmed" : r.Status == ReservationStatus.Expired || (r.Status == ReservationStatus.Pending && r.ExpiresAt <= now) ? "expired" : "pending";
                return new { r.Id, status = currentStatus, r.PassengerFirstName, r.PassengerLastName, currency = r.Currency, legs,
                    discountAmount = general ? (decimal?)r.DiscountAmount : null, totalPrice = general ? (decimal?)totalPrice : null };
            }).ToArray();
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { role = general ? AccessRoles.GeneralAdmin : AccessRoles.AirlineManager, airline = general ? null : airline, page = pageNumber, pageSize, total, totalPages = (total + pageSize - 1) / pageSize, reservations = output });
        }).RequireAuthorization().WithSummary("Yetkiye göre rezervasyonları listeler");
    }
}
