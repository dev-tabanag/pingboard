using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Utilities
{
    // Keeps the alert lists in step with the people in a workspace. Nothing is saved here: the caller saves.
    public static class AlertEmailExtensions
    {
        public static void AddAlertEmail(this ApplicationDbContext context, Guid workspaceId, string email)
        {
            context.AlertChannels.Add(new AlertChannel
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                Type = AlertChannelType.Email,
                Target = email,
                IsActive = true
            });
        }

        // For someone who leaves or is removed: they must not keep hearing about the workspace's outages.
        public static async Task RemoveAlertEmailAsync(this ApplicationDbContext context, Guid workspaceId, string email, CancellationToken cancellationToken = default)
        {
            var channels = await context.AlertChannels
                .Where(c => c.WorkspaceId == workspaceId && c.Type == AlertChannelType.Email && c.Target == email)
                .ToListAsync(cancellationToken);

            context.AlertChannels.RemoveRange(channels);
        }

        // For an account whose email changes: alerts follow it to the new address, in the user's own workspaces.
        public static async Task ChangeAlertEmailAsync(this ApplicationDbContext context, Guid userId, string oldEmail, string newEmail, CancellationToken cancellationToken = default)
        {
            var workspaceIds = context.WorkspaceMembers.Where(m => m.UserId == userId).Select(m => m.WorkspaceId);

            var channels = await context.AlertChannels
                .Where(c => workspaceIds.Contains(c.WorkspaceId) && c.Type == AlertChannelType.Email
                    && (c.Target == oldEmail || c.Target == newEmail))
                .ToListAsync(cancellationToken);

            foreach (var channel in channels.Where(c => c.Target == oldEmail))
            {
                // The new address may already be on the list: then the old entry just goes.
                if (channels.Any(c => c.WorkspaceId == channel.WorkspaceId && c.Target == newEmail))
                {
                    context.AlertChannels.Remove(channel);
                }
                else
                {
                    channel.Target = newEmail;
                }
            }
        }
    }
}
