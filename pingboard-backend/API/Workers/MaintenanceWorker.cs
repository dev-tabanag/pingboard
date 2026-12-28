using API.Services.Interfaces;
using API.Settings;
using Microsoft.Extensions.Options;

namespace API.Workers
{
    // Runs for as long as the API runs. Every hour (by default) it rolls the raw checks of the finished days up into
    // daily statistics, then deletes the raw checks that are past their plan's retention.
    // Several API instances can run it at the same time: both steps are safe to repeat.
    public class MaintenanceWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeProvider _timeProvider;
        private readonly MaintenanceWorkerSettings _settings;
        private readonly ILogger<MaintenanceWorker> _logger;

        public MaintenanceWorker(
            IServiceScopeFactory scopeFactory,
            TimeProvider timeProvider,
            IOptions<MaintenanceWorkerSettings> settings,
            ILogger<MaintenanceWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _timeProvider = timeProvider;
            _settings = settings.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("The maintenance worker is turned off (Maintenance:Enabled is false).");
                return;
            }

            _logger.LogInformation("The maintenance worker started: first run in {Seconds}s, then every {Minutes} min.",
                _settings.StartupDelaySeconds, _settings.RunIntervalMinutes);

            // The day of the last run that went far back to fill gaps. Null until one has succeeded.
            DateOnly? lastCatchUp = null;

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_settings.StartupDelaySeconds), stoppingToken);

                using var timer = new PeriodicTimer(TimeSpan.FromMinutes(_settings.RunIntervalMinutes));
                do
                {
                    var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
                    var catchUp = lastCatchUp != today;

                    try
                    {
                        await RunOnceAsync(catchUp ? _settings.CatchUpDays : _settings.RecentDays, stoppingToken);
                        if (catchUp)
                        {
                            lastCatchUp = today;
                        }
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        // A database hiccup must not stop the job for good: log it and try again at the next run.
                        _logger.LogError(exception, "The maintenance run failed. Trying again at the next run.");
                    }
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException)
            {
                // Shutting down.
            }
        }

        private async Task RunOnceAsync(int lookbackDays, CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var maintenance = scope.ServiceProvider.GetRequiredService<IMaintenanceService>();

            await maintenance.ExpireTrialsAsync(stoppingToken);

            // In this order: a day must be rolled up before its raw checks may be deleted.
            var rolledUp = await maintenance.RollUpDailyStatsAsync(lookbackDays, stoppingToken);
            var deleted = await maintenance.DeleteExpiredChecksAsync(_settings.DeleteBatchSize, stoppingToken);

            _logger.LogInformation("Maintenance run done (looked back {Days} days): {RolledUp} daily rows written, {Deleted} expired checks deleted.",
                lookbackDays, rolledUp, deleted);
        }
    }
}
