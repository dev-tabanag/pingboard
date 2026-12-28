namespace API.Services.Interfaces
{
    // The housekeeping of the check history, run by the MaintenanceWorker.
    public interface IMaintenanceService
    {
        // Rolls the raw checks of the finished UTC days up into MonitorDailyStats (one row per monitor and day):
        // today is never rolled up, because it isn't finished. `lookbackDays` is how many finished days back to
        // (re)calculate. Safe to run again and again, and from several API instances at once.
        // Returns how many daily rows were written.
        Task<int> RollUpDailyStatsAsync(int lookbackDays, CancellationToken cancellationToken = default);

        // Ends the free trials that ran out: the workspace goes back to the Free plan. Returns how many ended.
        Task<int> ExpireTrialsAsync(CancellationToken cancellationToken = default);

        // Deletes raw checks older than their workspace plan's CheckRetentionDays, but only for days that have
        // been rolled up, so the daily statistics are never lost. Works in batches. Returns how many were deleted.
        Task<int> DeleteExpiredChecksAsync(int batchSize, CancellationToken cancellationToken = default);
    }
}
