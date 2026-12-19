using API.Hubs;
using API.Models;
using API.Services.Interfaces;
using DataAccess;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class LiveUpdateService : ILiveUpdateService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<LiveHub> _hub;
        private readonly ILogger<LiveUpdateService> _logger;

        public LiveUpdateService(ApplicationDbContext context, IHubContext<LiveHub> hub, ILogger<LiveUpdateService> logger)
        {
            _context = context;
            _hub = hub;
            _logger = logger;
        }

        public async Task MonitorChangedAsync(MonitorChangedModel change)
        {
            try
            {
                // The receivers are read on every send, so someone removed from the workspace stops getting its
                // messages at once, even on a connection that is still open.
                var userIds = await _context.WorkspaceMembers
                    .Where(m => m.WorkspaceId == change.WorkspaceId)
                    .Select(m => m.UserId)
                    .ToListAsync();

                await _hub.Clients
                    .Users(userIds.Select(id => id.ToString()).ToList())
                    .SendAsync(LiveHub.MonitorChanged, change);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Could not send the live update for monitor {MonitorId}.", change.MonitorId);
            }
        }
    }
}
