using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class MaintenanceWindowService : IMaintenanceWindowService
    {
        private const int MaxOpenWindows = 50;
        private static readonly TimeSpan MaxLength = TimeSpan.FromDays(7);
        private static readonly TimeSpan MaxLeadTime = TimeSpan.FromDays(365);

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly TimeProvider _timeProvider;

        public MaintenanceWindowService(ApplicationDbContext context, IWorkspaceAccessService accessService, TimeProvider timeProvider)
        {
            _context = context;
            _accessService = accessService;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<List<MaintenanceWindowModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<MaintenanceWindowModel>>.Fail(access.Error!);
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;

            // The last 30 days of history are enough.
            var rows = await _context.MaintenanceWindows.AsNoTracking()
                .Where(m => m.WorkspaceId == workspaceId && m.EndsAt >= now.AddDays(-30))
                .OrderBy(m => m.StartsAt)
                .Select(m => new { m.Id, m.Name, m.MonitorId, MonitorName = m.Monitor!.Name, m.StartsAt, m.EndsAt })
                .ToListAsync(cancellationToken);

            return ServiceResult<List<MaintenanceWindowModel>>.Ok(rows.Select(m => new MaintenanceWindowModel
            {
                Id = m.Id,
                Name = m.Name!,
                MonitorId = m.MonitorId,
                MonitorName = m.MonitorName,
                StartsAt = m.StartsAt,
                EndsAt = m.EndsAt,
                Status = m.EndsAt <= now ? "Finished" : m.StartsAt > now ? "Upcoming" : "Active"
            }).ToList());
        }

        public async Task<ServiceResult<MaintenanceWindowModel>> CreateAsync(Guid userId, Guid workspaceId, CreateMaintenanceWindowRequestModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<MaintenanceWindowModel>.Fail(access.Error!);
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var starts = request.StartsAt!.Value.ToUniversalTime();
            var ends = request.EndsAt!.Value.ToUniversalTime();
            var name = request.Name.Trim();

            if (name.Length == 0)
            {
                return ServiceResult<MaintenanceWindowModel>.Fail(ServiceError.BadRequest("Give the maintenance a name."));
            }

            if (ends <= starts)
            {
                return ServiceResult<MaintenanceWindowModel>.Fail(ServiceError.BadRequest("The end must be after the start."));
            }

            if (ends - starts > MaxLength)
            {
                return ServiceResult<MaintenanceWindowModel>.Fail(ServiceError.BadRequest("Maintenance can last at most 7 days."));
            }

            if (ends <= now)
            {
                return ServiceResult<MaintenanceWindowModel>.Fail(ServiceError.BadRequest("The maintenance would already be over."));
            }

            if (starts > now + MaxLeadTime)
            {
                return ServiceResult<MaintenanceWindowModel>.Fail(ServiceError.BadRequest("Maintenance can be planned at most a year ahead."));
            }

            string? monitorName = null;
            if (request.MonitorId is { } monitorId)
            {
                monitorName = await _context.Monitors
                    .Where(m => m.Id == monitorId && m.WorkspaceId == workspaceId)
                    .Select(m => m.Name)
                    .FirstOrDefaultAsync(cancellationToken);
                if (monitorName is null)
                {
                    return ServiceResult<MaintenanceWindowModel>.Fail(ServiceError.BadRequest("That monitor doesn't exist in this workspace."));
                }
            }

            var open = await _context.MaintenanceWindows.CountAsync(m => m.WorkspaceId == workspaceId && m.EndsAt > now, cancellationToken);
            if (open >= MaxOpenWindows)
            {
                return ServiceResult<MaintenanceWindowModel>.Fail(ServiceError.Conflict($"A workspace can have up to {MaxOpenWindows} planned or running maintenance windows."));
            }

            var window = new MaintenanceWindow
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                MonitorId = request.MonitorId,
                Name = name,
                StartsAt = starts,
                EndsAt = ends,
                CreatedAt = now
            };
            _context.MaintenanceWindows.Add(window);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<MaintenanceWindowModel>.Ok(new MaintenanceWindowModel
            {
                Id = window.Id,
                Name = name,
                MonitorId = window.MonitorId,
                MonitorName = monitorName,
                StartsAt = starts,
                EndsAt = ends,
                Status = starts > now ? "Upcoming" : "Active"
            });
        }

        public async Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid windowId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            // Filtering by workspace means another workspace's window is simply "not found".
            var window = await _context.MaintenanceWindows.FirstOrDefaultAsync(m => m.Id == windowId && m.WorkspaceId == workspaceId, cancellationToken);
            if (window is null)
            {
                return ServiceResult.Fail(ServiceError.NotFound("Maintenance window not found."));
            }

            _context.MaintenanceWindows.Remove(window);
            await _context.SaveChangesAsync(cancellationToken);
            return ServiceResult.Ok();
        }
    }
}
