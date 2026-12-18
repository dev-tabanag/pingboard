using API.Models;
using API.Services.Interfaces;
using API.Settings;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.Extensions.Options;

namespace API.Workers
{
    // Runs for as long as the API runs. Every few seconds it takes the monitors that are due, checks them in
    // parallel (up to MaxConcurrentChecks), and records the results.
    public class MonitorWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IMonitorCheckerService _checker;
        private readonly MonitorWorkerSettings _settings;
        private readonly ILogger<MonitorWorker> _logger;
        private readonly SemaphoreSlim _freeSlots;
        private readonly HashSet<Task> _running = [];

        public MonitorWorker(
            IServiceScopeFactory scopeFactory,
            IMonitorCheckerService checker,
            IOptions<MonitorWorkerSettings> settings,
            ILogger<MonitorWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _checker = checker;
            _settings = settings.Value;
            _logger = logger;
            _freeSlots = new SemaphoreSlim(_settings.MaxConcurrentChecks, _settings.MaxConcurrentChecks);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("The monitor worker is turned off (MonitorWorker:Enabled is false).");
                return;
            }

            _logger.LogInformation("The monitor worker started: polling every {Seconds}s, up to {Max} checks at once.",
                _settings.PollIntervalSeconds, _settings.MaxConcurrentChecks);

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_settings.PollIntervalSeconds));

            try
            {
                do
                {
                    try
                    {
                        await StartDueChecksAsync(stoppingToken);
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        // A database hiccup must not stop the worker for good: log it and try again on the next tick.
                        _logger.LogError(exception, "The monitor worker could not start its checks. Trying again shortly.");
                    }
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException)
            {
                // Shutting down.
            }

            // Let the checks that are already running finish (they stop early when the app is stopping).
            Task[] unfinished;
            lock (_running)
            {
                unfinished = [.. _running];
            }

            await Task.WhenAll(unfinished);
        }

        private async Task StartDueChecksAsync(CancellationToken stoppingToken)
        {
            // Only take as many monitors as there are free slots, so a claimed monitor never waits for its turn.
            var freeSlots = _freeSlots.CurrentCount;
            if (freeSlots == 0)
            {
                return;
            }

            List<UptimeMonitor> due;
            using (var scope = _scopeFactory.CreateScope())
            {
                var checks = scope.ServiceProvider.GetRequiredService<IMonitorCheckService>();
                due = await checks.ClaimDueAsync(freeSlots, stoppingToken);
            }

            foreach (var monitor in due)
            {
                await _freeSlots.WaitAsync(stoppingToken);

                var task = Task.Run(() => RunCheckAsync(monitor, stoppingToken), CancellationToken.None);
                lock (_running)
                {
                    _running.Add(task);
                }

                _ = task.ContinueWith(finished =>
                {
                    lock (_running)
                    {
                        _running.Remove(finished);
                    }
                }, TaskScheduler.Default);
            }
        }

        private async Task RunCheckAsync(UptimeMonitor monitor, CancellationToken stoppingToken)
        {
            try
            {
                var outcome = await _checker.CheckAsync(monitor, stoppingToken);

                using var scope = _scopeFactory.CreateScope();
                var checks = scope.ServiceProvider.GetRequiredService<IMonitorCheckService>();

                // Saved even while the app is stopping, so a finished check is not thrown away.
                var change = await checks.RecordAsync(monitor.Id, outcome, CancellationToken.None);

                // Null when the monitor was deleted while it was being checked.
                if (change is null)
                {
                    return;
                }

                if (change.Previous != change.Current)
                {
                    _logger.LogInformation("Monitor {Name} changed from {Previous} to {Current}.",
                        change.MonitorName, change.Previous, change.Current);
                }

                // The incident and its alerts were saved by RecordAsync; the AlertWorker sends the alerts.
                if (change.OpenedIncidentId is { } openedId)
                {
                    _logger.LogWarning("Incident {IncidentId} opened for monitor {Name}.", openedId, change.MonitorName);
                }

                if (change.ResolvedIncidentId is { } resolvedId)
                {
                    _logger.LogInformation("Incident {IncidentId} resolved for monitor {Name}.", resolvedId, change.MonitorName);
                }

                // Sent after every check, so response times and "last checked" stay current in the browser.
                var liveUpdates = scope.ServiceProvider.GetRequiredService<ILiveUpdateService>();
                await liveUpdates.MonitorChangedAsync(new MonitorChangedModel
                {
                    WorkspaceId = change.WorkspaceId,
                    MonitorId = change.MonitorId,
                    StatusChanged = change.Previous != change.Current,
                    IncidentsChanged = change.OpenedIncidentId is not null || change.ResolvedIncidentId is not null
                });
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Stopped mid-check. The monitor is checked again once its lease runs out.
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Checking monitor {MonitorId} failed unexpectedly.", monitor.Id);
            }
            finally
            {
                _freeSlots.Release();
            }
        }
    }
}
