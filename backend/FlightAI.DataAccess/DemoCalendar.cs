using Microsoft.EntityFrameworkCore;

namespace FlightAI.DataAccess;

public static class DemoCalendar
{
    public static Task<int> RefreshAsync(FlightAiDbContext db, DateOnly today, CancellationToken cancellationToken = default) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "DemoFlights" ("FlightOfferId", "DepartureDate")
            SELECT "Id", {today} + "DaysLeft" FROM "FlightOffers"
            WHERE "DaysLeft" BETWEEN 1 AND 49
            ON CONFLICT ("FlightOfferId", "DepartureDate") DO NOTHING
            """, cancellationToken);
}
