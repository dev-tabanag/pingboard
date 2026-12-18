using API.Services.Interfaces;
using API.Settings;
using Microsoft.Extensions.Options;

namespace API.Workers
{
    // Sends the alerts that are waiting, one after the other. It is separate from the MonitorWorker, so a slow mail
    // server never delays a check. The waiting alerts are in the database, so a restart loses none.
    public class AlertWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly AlertWorkerSettings _settings;
        private readonly ILogger<AlertWorker> _logger;

        public AlertWorker(IServiceScopeFactory scopeFactory, IOptions<AlertWorkerSettings> settings, ILogger<AlertWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _settings = settings.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("The alert worker is turned off (AlertWorker:Enabled is false).");
                return;
            }

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_settings.PollIntervalSeconds));

            try
            {
                do
                {
                    try
                    {
                        while (await SendNextAsync(stoppingToken))
                        {
                        }
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        // A database hiccup must not stop alerts for good.
                        _logger.LogError(exception, "Sending alerts failed. Trying again shortly.");
                    }
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException)
            {
                // Shutting down.
            }
        }

        private async Task<bool> SendNextAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var delivery = scope.ServiceProvider.GetRequiredService<IAlertDeliveryService>();

            return await delivery.SendNextAsync(stoppingToken);
        }
    }
}
