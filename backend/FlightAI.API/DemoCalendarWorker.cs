using FlightAI.DataAccess;

namespace FlightAI.API;

public sealed class DemoCalendarState
{
    private int refreshedDay;
    public bool IsReady(DateOnly day) => Volatile.Read(ref refreshedDay) == day.DayNumber;
    public void MarkReady(DateOnly day) => Volatile.Write(ref refreshedDay, day.DayNumber);
}

public sealed class DemoCalendarWorker(IServiceScopeFactory scopes, DemoCalendarState state, ILogger<DemoCalendarWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        DateOnly? lastRefresh = null;
        while (!stoppingToken.IsCancellationRequested)
        {
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
            if (lastRefresh != today)
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<FlightAiDbContext>();
                    var added = await DemoCalendar.RefreshAsync(db, today, stoppingToken);
                    lastRefresh = today;
                    state.MarkReady(today);
                    logger.LogInformation("Demo calendar refreshed for {Date}; {Added} records added", today, added);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Demo calendar refresh failed; will retry");
                }
            }
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
