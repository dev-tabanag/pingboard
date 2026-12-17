using System.ComponentModel.DataAnnotations;

namespace API.Settings
{
    // Bound from the "Maintenance" section of appsettings. Settings of the background job that rolls raw checks
    // up into daily statistics and deletes the raw checks that are past their plan's retention.
    public class MaintenanceWorkerSettings
    {
        public const string SectionName = "Maintenance";

        // Set to false to run the API without the maintenance job.
        public bool Enabled { get; set; } = true;

        // How long after the API starts before the first run (so startup stays quick).
        [Range(0, 3600)]
        public int StartupDelaySeconds { get; set; } = 30;

        // How often the job runs after that.
        [Range(1, 1440)]
        public int RunIntervalMinutes { get; set; } = 60;

        // A normal run re-rolls this many finished days (yesterday and the day before), which is cheap.
        [Range(1, 30)]
        public int RecentDays { get; set; } = 2;

        // The first run after a start, and the first run of each new day, goes back this far to fill any gaps (for example
        // after the API was off for a few days). The statistics rely on every finished day within the raw-check retention
        // being rolled up, so this must be at least as long as the longest plan retention (90 days): that is the minimum.
        [Range(90, 400)]
        public int CatchUpDays { get; set; } = 100;

        // Expired checks are deleted in batches of this size, so one huge delete never locks the table.
        [Range(100, 100000)]
        public int DeleteBatchSize { get; set; } = 5000;
    }
}
