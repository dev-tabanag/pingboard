using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Utilities
{
    // Adds the alerts of an incident as "waiting to be sent". Nothing is saved here: the caller saves them together
    // with the incident, so an incident can't exist without its alerts. The AlertWorker sends them.
    public static class AlertQueueExtensions
    {
        public static async Task QueueDownAlertsAsync(this ApplicationDbContext context, Guid workspaceId, Guid incidentId, DateTime now, CancellationToken cancellationToken = default)
        {
            var channelIds = await context.AlertChannels
                .Where(c => c.WorkspaceId == workspaceId && c.IsActive && c.Type == AlertChannelType.Email)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);

            context.AddAlerts(incidentId, channelIds, AlertEvent.Down, now);
        }

        // "It recovered" only goes to those who were told it was down (or are about to be).
        public static async Task QueueRecoveryAlertsAsync(this ApplicationDbContext context, Guid incidentId, DateTime now, CancellationToken cancellationToken = default)
        {
            var channelIds = await context.AlertLogs
                .Where(l => l.IncidentId == incidentId && l.Event == AlertEvent.Down && (l.Success || l.NextAttemptAt != null))
                .Select(l => l.AlertChannelId)
                .ToListAsync(cancellationToken);

            context.AddAlerts(incidentId, channelIds, AlertEvent.Recovered, now);
        }

        private static void AddAlerts(this ApplicationDbContext context, Guid incidentId, List<Guid> channelIds, AlertEvent alertEvent, DateTime now)
        {
            context.AlertLogs.AddRange(channelIds.Select(channelId => new AlertLog
            {
                Id = Guid.NewGuid(),
                IncidentId = incidentId,
                AlertChannelId = channelId,
                Event = alertEvent,
                NextAttemptAt = now
            }));
        }
    }
}
