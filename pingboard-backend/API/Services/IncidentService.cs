using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class IncidentService : IIncidentService
    {
        private const int MaxPageSize = 100;
        private const int MaxChecksInDetail = 100;

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly TimeProvider _timeProvider;

        public IncidentService(ApplicationDbContext context, IWorkspaceAccessService accessService, TimeProvider timeProvider)
        {
            _context = context;
            _accessService = accessService;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<IncidentListModel>> GetAllAsync(
            Guid userId,
            Guid workspaceId,
            IncidentStatusFilterModel status,
            Guid? monitorId,
            int limit,
            int offset,
            CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<IncidentListModel>.Fail(access.Error!);
            }

            if (monitorId is not null
                && !await _context.Monitors.AnyAsync(m => m.Id == monitorId && m.WorkspaceId == workspaceId, cancellationToken))
            {
                return ServiceResult<IncidentListModel>.Fail(ServiceError.NotFound("Monitor not found."));
            }

            // An incident has no WorkspaceId of its own: it belongs to its monitor, so every query goes through it.
            var inWorkspace = _context.Incidents
                .AsNoTracking()
                .Where(i => i.Monitor!.WorkspaceId == workspaceId);

            var filtered = inWorkspace;
            if (monitorId is not null)
            {
                filtered = filtered.Where(i => i.MonitorId == monitorId);
            }

            filtered = status switch
            {
                IncidentStatusFilterModel.Ongoing => filtered.Where(i => i.ResolvedAt == null),
                IncidentStatusFilterModel.Resolved => filtered.Where(i => i.ResolvedAt != null),
                _ => filtered
            };

            var total = await filtered.CountAsync(cancellationToken);
            var ongoingCount = await inWorkspace.CountAsync(i => i.ResolvedAt == null, cancellationToken);

            var incidents = await filtered
                .Include(i => i.Monitor)
                .Include(i => i.SuspectedDeploy)
                .OrderByDescending(i => i.StartedAt)
                .ThenBy(i => i.Id)
                .Skip(Math.Max(offset, 0))
                .Take(Math.Clamp(limit, 1, MaxPageSize))
                .ToListAsync(cancellationToken);

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            return ServiceResult<IncidentListModel>.Ok(new IncidentListModel
            {
                Items = incidents.Select(i => IncidentMapper.ToResponse(i, now)).ToList(),
                Total = total,
                OngoingCount = ongoingCount
            });
        }

        public async Task<ServiceResult<IncidentDetailModel>> GetByIdAsync(Guid userId, Guid workspaceId, Guid incidentId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<IncidentDetailModel>.Fail(access.Error!);
            }

            // The workspace filter keeps an incident id from another workspace unreachable (404, not 403).
            var incident = await _context.Incidents
                .AsNoTracking()
                .Include(i => i.Monitor)
                .Include(i => i.SuspectedDeploy)
                .FirstOrDefaultAsync(i => i.Id == incidentId && i.Monitor!.WorkspaceId == workspaceId, cancellationToken);
            if (incident is null)
            {
                return ServiceResult<IncidentDetailModel>.Fail(ServiceError.NotFound("Incident not found."));
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var until = incident.ResolvedAt ?? now;

            // The checks from the first failure to the recovery check (which is recorded at ResolvedAt).
            var checks = await _context.CheckResults
                .AsNoTracking()
                .Where(c => c.MonitorId == incident.MonitorId && c.CheckedAt >= incident.StartedAt && c.CheckedAt <= until)
                .OrderByDescending(c => c.CheckedAt)
                .Take(MaxChecksInDetail)
                .ToListAsync(cancellationToken);

            return ServiceResult<IncidentDetailModel>.Ok(
                IncidentMapper.ToDetailResponse(incident, now, checks.Select(CheckResultMapper.ToResponse).ToList()));
        }
    }
}
