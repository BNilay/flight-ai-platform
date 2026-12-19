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
/// <param name="ReturnFlight">İsteğe bağlı dönüş uçuşu.</param>
public sealed record CreateReservationRequest(long DemoFlightId, decimal DisplayedPrice, string? PassengerFirstName,
    string? PassengerLastName, DateOnly? PassengerBirthDate, string? PassengerGender, string? PassengerPhone, string? ContactEmail,
    int? ExtraBaggageKg, decimal? DisplayedBaggageFee, string? SeatNumber, decimal? DisplayedSeatFee, ReturnFlightRequest? ReturnFlight = null);

public sealed record ReturnFlightRequest(long DemoFlightId, decimal DisplayedPrice, int? ExtraBaggageKg,
    decimal? DisplayedBaggageFee, string? SeatNumber, decimal? DisplayedSeatFee);
public sealed record SimulatedPaymentRequest(string? TestScenario, string? CampaignId = null);

public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this WebApplication app)
    {
        app.MapGet("/api/reservations/capabilities", () => Results.Ok(new { roundTrip = true }))
            .RequireAuthorization();
        app.MapGet("/api/flights/{id:long}/seats", async (long id, FlightAiDbContext db, CancellationToken ct) =>
        {
            var flight = await db.DemoFlights.AsNoTracking().Include(f => f.FlightOffer).SingleOrDefaultAsync(f => f.Id == id, ct);
            if (flight is null) return Results.NotFound(new { error = "Uçuş bulunamadı." });
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
            var daysLeft = flight.DepartureDate.DayNumber - today.DayNumber;
            if (daysLeft < 1 || daysLeft > 49 || flight.FlightOffer.DaysLeft != daysLeft) return Results.Conflict(new { error = "Uçuş artık seçilebilir değil." });
            var now = DateTimeOffset.UtcNow;
            var inventory = FlightInventory.From(flight);
            var occupied = await db.Reservations.AsNoTracking().Where(r => r.DepartureDate == inventory.Date && r.Airline == inventory.Airline && r.FlightCode == inventory.FlightCode && r.OriginCity == inventory.Origin && r.DestinationCity == inventory.Destination && r.CabinClass == inventory.Cabin && r.SeatNumber != null &&
                (r.Status == ReservationStatus.Confirmed || (r.Status == ReservationStatus.Pending && r.ExpiresAt > now)))
                .Select(r => r.SeatNumber!).ToListAsync(ct);
            var returnOccupied = await db.ReservationLegs.AsNoTracking().Where(l => l.DepartureDate == inventory.Date && l.Airline == inventory.Airline && l.FlightCode == inventory.FlightCode && l.OriginCity == inventory.Origin && l.DestinationCity == inventory.Destination && l.CabinClass == inventory.Cabin && l.Direction == 1 && l.SeatNumber != null &&
                (l.Reservation.Status == ReservationStatus.Confirmed || (l.Reservation.Status == ReservationStatus.Pending && l.Reservation.ExpiresAt > now)))
                .Select(l => l.SeatNumber!).ToListAsync(ct);
            occupied.AddRange(returnOccupied);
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
                    r.CampaignId, r.DiscountAmount, totalPrice = r.Price + (r.BaggageFee ?? 0) + (r.SeatFee ?? 0) + db.ReservationLegs.Where(l => l.ReservationId == r.Id && l.Direction == 1).Sum(l => (decimal?)(l.Price + (l.BaggageFee ?? 0) + (l.SeatFee ?? 0))).GetValueOrDefault() - r.DiscountAmount, currencyAssumption = r.Currency,
                    returnFlight = db.ReservationLegs.Where(l => l.ReservationId == r.Id && l.Direction == 1).Select(l => new { l.DemoFlightId, l.OriginCity, l.DestinationCity, l.DepartureDate, l.Airline, l.FlightCode, l.Price, l.BaggageFee, l.ExtraBaggageKg, l.SeatNumber, l.SeatFee }).FirstOrDefault(),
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
            DemoCalendarState calendar, CampaignService campaigns, CancellationToken cancellationToken) =>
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

            DemoFlight? returnFlight = null;
            string? returnSeat = null;
            decimal returnSeatFee = 0, returnBaggageFee = 0;
            if (request.ReturnFlight is { } back)
            {
                returnFlight = await db.DemoFlights.AsNoTracking().Include(f => f.FlightOffer).SingleOrDefaultAsync(f => f.Id == back.DemoFlightId, cancellationToken);
                if (returnFlight is null) return Results.NotFound(new { error = "Dönüş uçuşu bulunamadı." });
                var returnDays = returnFlight.DepartureDate.DayNumber - today.DayNumber;
                if (returnDays < 1 || returnDays > 49 || returnFlight.FlightOffer.DaysLeft != returnDays || returnFlight.DepartureDate < flight.DepartureDate || returnFlight.FlightOffer.OriginCity != offer.DestinationCity || returnFlight.FlightOffer.DestinationCity != offer.OriginCity)
                    return Results.BadRequest(new { error = "Dönüş rotası veya tarihi geçersiz." });
                if (back.DisplayedPrice != returnFlight.FlightOffer.Price) return Results.Conflict(new { error = "Dönüş uçuşu fiyatı değişti." });
                var fee = back.ExtraBaggageKg switch { 0 => 0m, 5 => 2500m, 10 => 5000m, _ => (decimal?)null };
                if (fee is null || back.DisplayedBaggageFee != fee) return Results.BadRequest(new { error = "Dönüş bagaj seçimi veya ücreti geçersiz." });
                returnBaggageFee = fee.Value;
                returnSeat = string.IsNullOrWhiteSpace(back.SeatNumber) ? null : back.SeatNumber.Trim().ToUpperInvariant();
                if (returnSeat is not null && !SeatPlan.Seats(returnFlight.FlightOffer.CabinClass).Contains(returnSeat)) return Results.BadRequest(new { error = "Dönüş koltuğu geçersiz." });
                returnSeatFee = returnSeat is null ? 0 : SeatPlan.Fee(returnSeat, returnFlight.FlightOffer.CabinClass);
                if (back.DisplayedSeatFee != returnSeatFee) return Results.Conflict(new { error = "Dönüş koltuk ücreti geçersiz." });
            }

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var outboundInventory = FlightInventory.From(flight);
            var returnInventory = returnFlight is null ? null : FlightInventory.From(returnFlight);
            foreach (var key in new[] { outboundInventory.LockKey(), returnInventory?.LockKey() ?? outboundInventory.LockKey() }.Distinct().Order())
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
            // Count unnamed seats too. The lock serializes the count and insert for both trip legs.
            var capacityCheckTime = DateTimeOffset.UtcNow;
            foreach (var check in new[] { (Inventory: outboundInventory, Seat: seat, Direction: "Gidiş"), (Inventory: returnInventory, Seat: returnSeat, Direction: "Dönüş") })
            {
                if (check.Inventory is not { } inventory) continue;
                var outboundQuery = db.Reservations.Where(r => r.DepartureDate == inventory.Date && r.Airline == inventory.Airline && r.FlightCode == inventory.FlightCode && r.OriginCity == inventory.Origin && r.DestinationCity == inventory.Destination && r.CabinClass == inventory.Cabin &&
                    (r.Status == ReservationStatus.Confirmed || (r.Status == ReservationStatus.Pending && r.ExpiresAt > capacityCheckTime)));
                var returnQuery = db.ReservationLegs.Where(l => l.DepartureDate == inventory.Date && l.Airline == inventory.Airline && l.FlightCode == inventory.FlightCode && l.OriginCity == inventory.Origin && l.DestinationCity == inventory.Destination && l.CabinClass == inventory.Cabin && l.Direction == 1 &&
                    (l.Reservation.Status == ReservationStatus.Confirmed || (l.Reservation.Status == ReservationStatus.Pending && l.Reservation.ExpiresAt > capacityCheckTime)));
                var activeOutbound = await outboundQuery.CountAsync(cancellationToken);
                var activeReturn = await returnQuery.CountAsync(cancellationToken);
                if (activeOutbound + activeReturn >= SeatPlan.Capacity(inventory.Cabin))
                    return Results.Conflict(new { error = $"{check.Direction} uçuşunda boş yer kalmadı. Lütfen başka bir uçuş seçin." });
                if (check.Seat is not null && (await outboundQuery.AnyAsync(r => r.SeatNumber == check.Seat, cancellationToken) ||
                    await returnQuery.AnyAsync(l => l.SeatNumber == check.Seat, cancellationToken)))
                    return Results.Conflict(new { error = "Seçilen koltuk artık dolu. Lütfen başka bir koltuk seçin." });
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
            db.ReservationLegs.Add(new ReservationLeg { ReservationId = reservation.Id, Direction = 0, DemoFlightId = flight.Id,
                Price = offer.Price, Currency = "INR", Airline = offer.Airline, FlightCode = offer.FlightCode,
                OriginCity = offer.OriginCity, DestinationCity = offer.DestinationCity, DepartureDate = flight.DepartureDate,
                DepartureCategory = offer.DepartureCategory, ArrivalCategory = offer.ArrivalCategory, CabinClass = offer.CabinClass,
                Stops = offer.Stops, DurationHours = offer.DurationHours, ExtraBaggageKg = request.ExtraBaggageKg,
                BaggageFee = baggageFee, SeatNumber = seat, SeatFee = seatFee });
            if (returnFlight is not null && request.ReturnFlight is { } returnRequest)
            {
                var backOffer = returnFlight.FlightOffer;
                db.ReservationLegs.Add(new ReservationLeg { ReservationId = reservation.Id, Direction = 1, DemoFlightId = returnFlight.Id,
                    Price = backOffer.Price, Currency = "INR", Airline = backOffer.Airline, FlightCode = backOffer.FlightCode,
                    OriginCity = backOffer.OriginCity, DestinationCity = backOffer.DestinationCity, DepartureDate = returnFlight.DepartureDate,
                    DepartureCategory = backOffer.DepartureCategory, ArrivalCategory = backOffer.ArrivalCategory, CabinClass = backOffer.CabinClass,
                    Stops = backOffer.Stops, DurationHours = backOffer.DurationHours, ExtraBaggageKg = returnRequest.ExtraBaggageKg,
                    BaggageFee = returnBaggageFee, SeatNumber = returnSeat, SeatFee = returnSeatFee });
            }
            var segment = await campaigns.SegmentForUser(userId, cancellationToken);
            var definitions = await db.CampaignDefinitions.AsNoTracking().Where(c => c.Active && c.Segment == segment).ToListAsync(cancellationToken);
            var campaignTrips = new List<CampaignTrip> { new(offer.CabinClass, offer.Stops, offer.Price, offer.Airline) };
            if (returnFlight is not null)
            {
                var returnOffer = returnFlight.FlightOffer;
                campaignTrips.Add(new CampaignTrip(returnOffer.CabinClass, returnOffer.Stops, returnOffer.Price, returnOffer.Airline));
            }
            foreach (var campaign in definitions)
                if (await campaigns.NextAvailable(userId, campaign.Id, cancellationToken) is null)
                    db.ReservationCampaigns.Add(new ReservationCampaign { ReservationId = reservation.Id, CampaignId = campaign.Id,
                        Name = campaign.Name, Percent = campaign.Percent, DiscountAmount = CampaignService.Discount(campaign, campaignTrips) });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(new
            {
                simulation = true, id = reservation.Id, status = "pending", reservation.CreatedAt,
                reservation.ExpiresAt, reservation.Price, reservation.ExtraBaggageKg, reservation.BaggageFee, reservation.SeatNumber, reservation.SeatFee,
                totalPrice = reservation.Price + reservation.BaggageFee.GetValueOrDefault() + reservation.SeatFee.GetValueOrDefault() + (returnFlight?.FlightOffer.Price ?? 0) + returnBaggageFee + returnSeatFee, currencyAssumption = reservation.Currency,
                returnFlight = returnFlight is null ? null : new { originCity = returnFlight.FlightOffer.OriginCity, destinationCity = returnFlight.FlightOffer.DestinationCity, returnFlight.DepartureDate, price = returnFlight.FlightOffer.Price, baggageFee = returnBaggageFee, seatNumber = returnSeat, seatFee = returnSeatFee },
                reservation.Airline, reservation.FlightCode, reservation.OriginCity, reservation.DestinationCity,
                reservation.DepartureDate, reservation.DepartureCategory, reservation.ArrivalCategory,
                reservation.CabinClass, reservation.Stops, reservation.DurationHours,
                reservation.PassengerFirstName, reservation.PassengerLastName, reservation.PassengerBirthDate,
                reservation.PassengerGender, reservation.PassengerPhone, reservation.ContactEmail
            });
        }).RequireAuthorization()
          .WithSummary("Seçilen uçuş için bekleyen simülasyon rezervasyonu oluşturur")
          .WithDescription("Önce GET /api/flights ile arama yapın. Seçilen uçuşun id değerini demoFlightId, price değerini displayedPrice olarak gönderin. Sayılar güncel arama sonucundan alınmalıdır.");

        app.MapPost("/api/reservations/{id:long}/payment", async (long id, SimulatedPaymentRequest request,
            [FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken,
            HttpContext context, IAntiforgery antiforgery, FlightAiDbContext db, CampaignService campaigns,
            CancellationToken cancellationToken) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
                return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Results.Unauthorized();
            if (id <= 0) return Results.BadRequest(new { error = "Geçerli bir rezervasyon numarası girin." });
            if (request.TestScenario is not ("approved" or "declined"))
                return Results.BadRequest(new { error = "Geçerli bir test kartı seçin." });

            var outboundInventory = await db.Reservations.AsNoTracking().Where(r => r.Id == id && r.ApplicationUserId == userId)
                .Select(r => new FlightInventory(r.DepartureDate, r.Airline, r.FlightCode, r.OriginCity, r.DestinationCity, r.CabinClass)).SingleOrDefaultAsync(cancellationToken);
            if (outboundInventory is null) return Results.NotFound(new { error = "Rezervasyon bulunamadı." });
            var returnInventory = await db.ReservationLegs.AsNoTracking().Where(l => l.ReservationId == id && l.Direction == 1)
                .Select(l => new FlightInventory(l.DepartureDate, l.Airline, l.FlightCode, l.OriginCity, l.DestinationCity, l.CabinClass)).SingleOrDefaultAsync(cancellationToken);
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            foreach (var key in new[] { outboundInventory.LockKey(), returnInventory?.LockKey() ?? outboundInventory.LockKey(), FlightInventory.UserLockKey(userId) }.Distinct().Order())
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);

            decimal discount = 0;
            if (!string.IsNullOrWhiteSpace(request.CampaignId))
            {
                var campaign = await db.ReservationCampaigns.AsNoTracking().SingleOrDefaultAsync(c => c.ReservationId == id && c.CampaignId == request.CampaignId, cancellationToken);
                if (campaign is null || await campaigns.NextAvailable(userId, campaign.CampaignId, cancellationToken) is not null)
                    return Results.Conflict(new { error = "Kampanya artık kullanılamıyor. Lütfen seçiminizi yenileyin." });
                discount = campaign.DiscountAmount;
                if (discount <= 0) return Results.Conflict(new { error = "Kampanya seçilen uçuş için uygun değil." });
            }

            if (request.TestScenario == "declined")
            {
                var paymentTime = DateTimeOffset.UtcNow;
                var active = await db.Reservations.AnyAsync(r => r.Id == id && r.ApplicationUserId == userId &&
                    r.Status == ReservationStatus.Pending && r.ExpiresAt > paymentTime, cancellationToken);
                if (!active) return Results.Conflict(new { error = "Ödeme yapılamadı: rezervasyonun süresi dolmuş veya durumu değişmiş." });
                return Results.BadRequest(new { error = "Test ödemesi başarısız. Rezervasyon süresi içinde tekrar deneyebilirsin." });
            }

            // The status, owner and deadline are checked by PostgreSQL in the same update.
            // clock_timestamp() is evaluated during the update, including after lock waits.
            var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE "Reservations"
                SET "Status" = {(int)ReservationStatus.Confirmed}, "ConfirmedAt" = clock_timestamp(), "CampaignId" = {request.CampaignId}, "DiscountAmount" = {discount}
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
            var returnLeg = await db.ReservationLegs.AsNoTracking().Where(l => l.ReservationId == id && l.Direction == 1)
                .Select(l => new { l.Price, l.BaggageFee, l.SeatFee }).SingleOrDefaultAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(new { simulation = true, paymentStatus = "approved", reservation.Id, status = "confirmed", reservation.ConfirmedAt,
                reservation.Price, reservation.ExtraBaggageKg, reservation.BaggageFee, reservation.SeatNumber, reservation.SeatFee,
                campaignId = request.CampaignId, discountAmount = discount, totalPrice = reservation.Price + reservation.BaggageFee.GetValueOrDefault() + reservation.SeatFee.GetValueOrDefault() + (returnLeg?.Price ?? 0) + (returnLeg?.BaggageFee ?? 0) + (returnLeg?.SeatFee ?? 0) - discount, currencyAssumption = reservation.Currency, reservation.FlightCode,
                reservation.OriginCity, reservation.DestinationCity, reservation.DepartureDate });
        }).RequireAuthorization()
          .WithSummary("Test ödemesini simüle eder ve başarılıysa rezervasyonu onaylar")
          .WithDescription("Gerçek ödeme alınmaz. Yalnızca test senaryosu gönderilir; kart bilgileri sunucuya iletilmez.");
    }
}
