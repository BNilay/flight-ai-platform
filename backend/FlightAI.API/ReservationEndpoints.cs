using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using FlightAI.DataAccess;
using FlightAI.Entities;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlightAI.API;

/// <summary>Arama sonucundan seçilen uçuşun bilgileri. Değerleri güncel arama yanıtından alın.</summary>
/// <param name="DemoFlightId">GET /api/flights yanıtındaki id alanı; offerId değil.</param>
/// <param name="DisplayedPrice">Aynı uçuşun GET /api/flights yanıtındaki price değeri.</param>
/// <param name="PassengerFirstName">Yolcunun adı.</param>
/// <param name="PassengerLastName">Yolcunun soyadı.</param>
/// <param name="PassengerBirthDate">Yolcunun doğum tarihi.</param>
/// <param name="PassengerGender">İsteğe bağlı cinsiyet beyanı.</param>
/// <param name="PassengerPhone">Yolcunun iletişim telefonu.</param>
/// <param name="ContactEmail">Rezervasyon iletişim e-postası.</param>
/// <param name="ExtraBaggageKg">Simülasyonda seçilen ek kayıtlı bagaj: 0, 5 veya 10 kg.</param>
/// <param name="DisplayedBaggageFee">Kullanıcıya gösterilen ek bagaj ücreti.</param>
/// <param name="SeatNumber">İsteğe bağlı simülasyon koltuk numarası.</param>
/// <param name="DisplayedSeatFee">Gösterilen koltuk ücreti.</param>
public sealed record CreateReservationRequest(long DemoFlightId, decimal DisplayedPrice, string? PassengerFirstName,
    string? PassengerLastName, DateOnly? PassengerBirthDate, string? PassengerGender, string? PassengerPhone, string? ContactEmail,
    int? ExtraBaggageKg, decimal? DisplayedBaggageFee, string? SeatNumber, decimal? DisplayedSeatFee);

public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this WebApplication app)
    {
        app.MapGet("/api/flights/{id:long}/seats", async (long id, FlightAiDbContext db, CancellationToken ct) =>
        {
            var flight = await db.DemoFlights.AsNoTracking().Include(f => f.FlightOffer).SingleOrDefaultAsync(f => f.Id == id, ct);
            if (flight is null) return Results.NotFound(new { error = "Uçuş bulunamadı." });
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
            var daysLeft = flight.DepartureDate.DayNumber - today.DayNumber;
            if (daysLeft < 1 || daysLeft > 49 || flight.FlightOffer.DaysLeft != daysLeft) return Results.Conflict(new { error = "Uçuş artık seçilebilir değil." });
            var now = DateTimeOffset.UtcNow;
            var occupied = await db.Reservations.AsNoTracking().Where(r => r.DemoFlightId == id && r.SeatNumber != null &&
                (r.Status == ReservationStatus.Confirmed || (r.Status == ReservationStatus.Pending && r.ExpiresAt > now)))
                .Select(r => r.SeatNumber!).ToListAsync(ct);
            var cabin = flight.FlightOffer.CabinClass;
            return Results.Ok(new { simulation = true, cabinClass = cabin, seats = SeatPlan.Seats(cabin).Select(s => new { number = s, fee = SeatPlan.Fee(s, cabin), occupied = occupied.Contains(s) }) });
        }).RequireAuthorization().WithSummary("Simülasyon koltuk planını ve müsaitliği gösterir");
        app.MapGet("/api/reservations", async (HttpContext context, FlightAiDbContext db,
            CancellationToken cancellationToken) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Results.Unauthorized();
            var now = DateTimeOffset.UtcNow;
            var reservations = await db.Reservations.AsNoTracking()
                .Where(r => r.ApplicationUserId == userId)
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Select(r => new
                {
                    r.Id,
                    status = r.Status == ReservationStatus.Confirmed ? "confirmed" :
                        r.Status == ReservationStatus.Expired || (r.Status == ReservationStatus.Pending && r.ExpiresAt <= now)
                            ? "expired" : "pending",
                    r.CreatedAt, r.ExpiresAt, r.ConfirmedAt, r.Price, r.ExtraBaggageKg, r.BaggageFee, r.SeatNumber, r.SeatFee,
                    totalPrice = r.Price + (r.BaggageFee ?? 0) + (r.SeatFee ?? 0), currencyAssumption = r.Currency,
                    r.Airline, r.FlightCode, r.OriginCity, r.DestinationCity, r.DepartureDate,
                    r.DepartureCategory, r.ArrivalCategory, r.CabinClass, r.Stops, r.DurationHours,
                    r.PassengerFirstName, r.PassengerLastName, r.PassengerBirthDate, r.PassengerGender, r.PassengerPhone, r.ContactEmail
                }).ToListAsync(cancellationToken);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { simulation = true, count = reservations.Count, reservations });
        }).RequireAuthorization()
          .WithSummary("Giriş yapan kullanıcının simülasyon rezervasyonlarını listeler")
          .WithDescription("Süresi dolan bekleyen kayıtlar expired olarak gösterilir; diğer kullanıcıların kayıtları listelenmez.");

        app.MapPost("/api/reservations", async (CreateReservationRequest request,
            [FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken,
            HttpContext context, IAntiforgery antiforgery, FlightAiDbContext db,
            DemoCalendarState calendar, CancellationToken cancellationToken) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
                return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Results.Unauthorized();
            if (request.DemoFlightId <= 0 || request.DisplayedPrice < 0)
                return Results.BadRequest(new { error = "Geçerli bir uçuş ve fiyat girilmelidir." });
            var baggageFee = request.ExtraBaggageKg switch { 0 => 0m, 5 => 2500m, 10 => 5000m, _ => (decimal?)null };
            if (baggageFee is null) return Results.BadRequest(new { error = "Geçerli bir ek bagaj seçimi yapın." });
            if (request.DisplayedBaggageFee != baggageFee) return Results.Conflict(new { error = "Bagaj ücreti değişti veya geçersiz. Lütfen seçiminizi yeniden kontrol edin." });

            var now = DateTimeOffset.UtcNow;
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
            var firstName = request.PassengerFirstName?.Trim();
            var lastName = request.PassengerLastName?.Trim();
            var phone = request.PassengerPhone?.Trim();
            var email = request.ContactEmail?.Trim();
            var gender = string.IsNullOrWhiteSpace(request.PassengerGender) ? null : request.PassengerGender.Trim();
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(firstName) || firstName.Length > 100) errors["passengerFirstName"] = ["Yolcu adı zorunludur ve en fazla 100 karakter olabilir."];
            if (string.IsNullOrWhiteSpace(lastName) || lastName.Length > 100) errors["passengerLastName"] = ["Yolcu soyadı zorunludur ve en fazla 100 karakter olabilir."];
            if (request.PassengerBirthDate is null || request.PassengerBirthDate < new DateOnly(1900, 1, 1) || request.PassengerBirthDate > today) errors["passengerBirthDate"] = ["Geçerli bir doğum tarihi girin."];
            if (gender is not (null or "female" or "male" or "other" or "prefer_not_to_say")) errors["passengerGender"] = ["Geçerli bir cinsiyet seçin."];
            if (string.IsNullOrWhiteSpace(phone) || phone.Length > 30 || !new PhoneAttribute().IsValid(phone)) errors["passengerPhone"] = ["Geçerli bir yolcu telefonu girin."];
            if (string.IsNullOrWhiteSpace(email) || email.Length > 256 || !new EmailAddressAttribute().IsValid(email)) errors["contactEmail"] = ["Geçerli bir iletişim e-postası girin."];
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            if (!calendar.IsReady(today))
                return Results.Json(new { error = "Uçuş takvimi hazırlanıyor, lütfen tekrar deneyin." }, statusCode: 503);
            var flight = await db.DemoFlights.AsNoTracking().Include(f => f.FlightOffer)
                .SingleOrDefaultAsync(f => f.Id == request.DemoFlightId, cancellationToken);
            if (flight is null) return Results.NotFound(new { error = "Uçuş bulunamadı." });
            var daysLeft = flight.DepartureDate.DayNumber - today.DayNumber;
            if (daysLeft < 1 || daysLeft > 49 || flight.FlightOffer.DaysLeft != daysLeft)
                return Results.Conflict(new { error = "Bu uçuş artık seçilebilir değil. Lütfen yeniden arama yapın." });
            var offer = flight.FlightOffer;
            if (request.DisplayedPrice != offer.Price)
                return Results.Conflict(new { error = "Fiyat değişti. Lütfen uçuşları yeniden arayın." });

            var seat = string.IsNullOrWhiteSpace(request.SeatNumber) ? null : request.SeatNumber.Trim().ToUpperInvariant();
            if (seat is not null && !SeatPlan.Seats(offer.CabinClass).Contains(seat)) return Results.BadRequest(new { error = "Seçilen koltuk bu sınıf için geçersiz." });
            var seatFee = seat is null ? 0m : SeatPlan.Fee(seat, offer.CabinClass);
            if (request.DisplayedSeatFee != seatFee) return Results.Conflict(new { error = "Koltuk ücreti geçersiz veya değişti. Lütfen yeniden seçin." });

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            // Serialize seat allocation and confirmation for this demo flight across API instances.
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({flight.Id})", cancellationToken);
            if (seat is not null)
            {
                var occupied = await db.Reservations.FromSqlInterpolated($"""
                    SELECT * FROM "Reservations" WHERE "DemoFlightId" = {flight.Id} AND "SeatNumber" = {seat}
                    AND ("Status" = {(int)ReservationStatus.Confirmed} OR ("Status" = {(int)ReservationStatus.Pending} AND "ExpiresAt" > clock_timestamp()))
                    """).AsNoTracking().AnyAsync(cancellationToken);
                if (occupied) return Results.Conflict(new { error = "Bu koltuk artık dolu. Lütfen başka bir koltuk seçin." });
            }
            now = DateTimeOffset.UtcNow;

            var reservation = new Reservation
            {
                ApplicationUserId = userId, DemoFlightId = flight.Id, Status = ReservationStatus.Pending,
                CreatedAt = now, ExpiresAt = now.AddMinutes(10), Price = offer.Price, Currency = "INR",
                Airline = offer.Airline, FlightCode = offer.FlightCode, OriginCity = offer.OriginCity,
                DestinationCity = offer.DestinationCity, DepartureDate = flight.DepartureDate,
                DepartureCategory = offer.DepartureCategory, ArrivalCategory = offer.ArrivalCategory,
                CabinClass = offer.CabinClass, Stops = offer.Stops, DurationHours = offer.DurationHours,
                PassengerFirstName = firstName, PassengerLastName = lastName, PassengerBirthDate = request.PassengerBirthDate,
                PassengerGender = gender, PassengerPhone = phone, ContactEmail = email,
                ExtraBaggageKg = request.ExtraBaggageKg, BaggageFee = baggageFee, SeatNumber = seat, SeatFee = seatFee
            };
            db.Reservations.Add(reservation);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(new
            {
                simulation = true, id = reservation.Id, status = "pending", reservation.CreatedAt,
                reservation.ExpiresAt, reservation.Price, reservation.ExtraBaggageKg, reservation.BaggageFee, reservation.SeatNumber, reservation.SeatFee,
                totalPrice = reservation.Price + reservation.BaggageFee.GetValueOrDefault() + reservation.SeatFee.GetValueOrDefault(), currencyAssumption = reservation.Currency,
                reservation.Airline, reservation.FlightCode, reservation.OriginCity, reservation.DestinationCity,
                reservation.DepartureDate, reservation.DepartureCategory, reservation.ArrivalCategory,
                reservation.CabinClass, reservation.Stops, reservation.DurationHours,
                reservation.PassengerFirstName, reservation.PassengerLastName, reservation.PassengerBirthDate,
                reservation.PassengerGender, reservation.PassengerPhone, reservation.ContactEmail
            });
        }).RequireAuthorization()
          .WithSummary("Seçilen uçuş için bekleyen simülasyon rezervasyonu oluşturur")
          .WithDescription("Önce GET /api/flights ile arama yapın. Seçilen uçuşun id değerini demoFlightId, price değerini displayedPrice olarak gönderin. Sayılar güncel arama sonucundan alınmalıdır.");

        app.MapPost("/api/reservations/{id:long}/confirm", async (long id,
            [FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken,
            HttpContext context, IAntiforgery antiforgery, FlightAiDbContext db,
            CancellationToken cancellationToken) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
                return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Results.Unauthorized();
            if (id <= 0) return Results.BadRequest(new { error = "Geçerli bir rezervasyon numarası girin." });

            var flightId = await db.Reservations.AsNoTracking().Where(r => r.Id == id && r.ApplicationUserId == userId)
                .Select(r => (long?)r.DemoFlightId).SingleOrDefaultAsync(cancellationToken);
            if (flightId is null) return Results.NotFound(new { error = "Rezervasyon bulunamadı." });
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({flightId.Value})", cancellationToken);

            // The status, owner and deadline are checked by PostgreSQL in the same update.
            // clock_timestamp() is evaluated during the update, including after lock waits.
            var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE "Reservations"
                SET "Status" = {(int)ReservationStatus.Confirmed}, "ConfirmedAt" = clock_timestamp()
                WHERE "Id" = {id} AND "ApplicationUserId" = {userId}
                  AND "Status" = {(int)ReservationStatus.Pending}
                  AND "ExpiresAt" > clock_timestamp()
                """, cancellationToken);
            var reservation = await db.Reservations.AsNoTracking()
                .Where(r => r.Id == id && r.ApplicationUserId == userId)
                .Select(r => new { r.Id, r.Status, r.ExpiresAt, r.ConfirmedAt, r.Price, r.ExtraBaggageKg, r.BaggageFee, r.SeatNumber, r.SeatFee, r.Currency,
                    r.FlightCode, r.OriginCity, r.DestinationCity, r.DepartureDate })
                .SingleOrDefaultAsync(cancellationToken);
            if (reservation is null) return Results.NotFound(new { error = "Rezervasyon bulunamadı." });
            if (updated == 0)
                return Results.Conflict(new { error = "Rezervasyon onaylanamadı: süresi dolmuş veya durumu artık beklemede değil." });
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(new { simulation = true, reservation.Id, status = "confirmed", reservation.ConfirmedAt,
                reservation.Price, reservation.ExtraBaggageKg, reservation.BaggageFee, reservation.SeatNumber, reservation.SeatFee,
                totalPrice = reservation.Price + reservation.BaggageFee.GetValueOrDefault() + reservation.SeatFee.GetValueOrDefault(), currencyAssumption = reservation.Currency, reservation.FlightCode,
                reservation.OriginCity, reservation.DestinationCity, reservation.DepartureDate });
        }).RequireAuthorization()
          .WithSummary("Bekleyen simülasyon rezervasyonunu onaylar")
          .WithDescription("Yalnızca giriş yapan kullanıcının bekleyen ve süresi dolmamış rezervasyonu onaylanır; kayıtlı fiyat korunur.");
    }
}
