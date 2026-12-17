namespace API.Services.Interfaces
{
    // One monitor's checks on one UTC day. AverageResponseTimeMs and MaxResponseTimeMs are over the successful checks,
    // so they are null on a day without any.
    public record DailyTotals(Guid MonitorId, DateOnly Date, int TotalChecks, int UpChecks, double? AverageResponseTimeMs, int? MaxResponseTimeMs);

    // Reads the per-day numbers that the uptime statistics are built from. A finished day comes from the
    // MonitorDailyStats table (rolled up by the maintenance job, and still there after the raw checks are deleted).
    // A day that is not rolled up yet (today, or yesterday before the job has run) is calculated from the raw checks.
    // To stay cheap it reads raw checks only for the days after a monitor's latest rolled-up day. That is correct because
    // the maintenance job rolls up every finished day (see MaintenanceWorkerSettings.CatchUpDays), so no unrolled day
    // with raw checks lies before a rolled one.
    public interface IDailyStatsService
    {
        // One entry per monitor and day that had checks, between the two dates (inclusive, UTC days). Not ordered.
        // The caller must already have verified that the monitors belong to the workspace the user is allowed to see.
        Task<List<DailyTotals>> GetAsync(IReadOnlyCollection<Guid> monitorIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    }
}
