using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class StatusPageService : IStatusPageService
    {
        private static readonly ServiceError PageNotFound = ServiceError.NotFound("Status page not found.");
        private static readonly ServiceError AddressTaken = ServiceError.Conflict("This address is already taken. Choose another one.");

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly IPublicStatusService _publicStatus;
        private readonly TimeProvider _timeProvider;

        public StatusPageService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            IPublicStatusService publicStatus,
            TimeProvider timeProvider)
        {
            _context = context;
            _accessService = accessService;
            _publicStatus = publicStatus;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<List<StatusPageResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<StatusPageResponseModel>>.Fail(access.Error!);
            }

            var pages = await _context.StatusPages
                .AsNoTracking()
                .Include(p => p.StatusPageMonitors)
                .Where(p => p.WorkspaceId == workspaceId)
                .OrderBy(p => p.CreatedAt)
                .ToListAsync(cancellationToken);

            return ServiceResult<List<StatusPageResponseModel>>.Ok(pages.Select(ToResponse).ToList());
        }

        public async Task<ServiceResult<StatusPageResponseModel>> CreateAsync(Guid userId, Guid workspaceId, StatusPageRequestModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<StatusPageResponseModel>.Fail(access.Error!);
            }

            var plan = access.Value!.Workspace!.Plan!;
            var count = await _context.StatusPages.CountAsync(p => p.WorkspaceId == workspaceId, cancellationToken);
            if (count >= plan.MaxStatusPages)
            {
                return ServiceResult<StatusPageResponseModel>.Fail(ServiceError.Conflict(
                    $"The {plan.Name} plan includes {plan.MaxStatusPages} status {(plan.MaxStatusPages == 1 ? "page" : "pages")}. Upgrade to add more."));
            }

            var page = new StatusPage
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };
            _context.StatusPages.Add(page);

            return await ApplyAndSaveAsync(page, request, cancellationToken);
        }

        public async Task<ServiceResult<StatusPageResponseModel>> UpdateAsync(Guid userId, Guid workspaceId, Guid statusPageId, StatusPageRequestModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<StatusPageResponseModel>.Fail(access.Error!);
            }

            var page = await _context.StatusPages
                .Include(p => p.StatusPageMonitors)
                .FirstOrDefaultAsync(p => p.Id == statusPageId && p.WorkspaceId == workspaceId, cancellationToken);
            if (page is null)
            {
                return ServiceResult<StatusPageResponseModel>.Fail(PageNotFound);
            }

            var oldSlug = page.Slug!;
            var result = await ApplyAndSaveAsync(page, request, cancellationToken);
            if (result.IsSuccess)
            {
                _publicStatus.Forget(oldSlug);
                _publicStatus.Forget(request.Slug);
            }

            return result;
        }

        public async Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid statusPageId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            var page = await _context.StatusPages
                .FirstOrDefaultAsync(p => p.Id == statusPageId && p.WorkspaceId == workspaceId, cancellationToken);
            if (page is null)
            {
                return ServiceResult.Fail(PageNotFound);
            }

            _context.StatusPages.Remove(page);
            await _context.SaveChangesAsync(cancellationToken);
            _publicStatus.Forget(page.Slug!);

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult<PublicStatusPageModel>> PreviewAsync(Guid userId, Guid workspaceId, Guid statusPageId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<PublicStatusPageModel>.Fail(access.Error!);
            }

            var exists = await _context.StatusPages
                .AnyAsync(p => p.Id == statusPageId && p.WorkspaceId == workspaceId, cancellationToken);
            var model = exists ? await _publicStatus.BuildAsync(statusPageId, cancellationToken) : null;

            return model is null
                ? ServiceResult<PublicStatusPageModel>.Fail(PageNotFound)
                : ServiceResult<PublicStatusPageModel>.Ok(model);
        }

        // Puts the request's values on the page (new, or loaded with its monitors) and saves.
        private async Task<ServiceResult<StatusPageResponseModel>> ApplyAndSaveAsync(StatusPage page, StatusPageRequestModel request, CancellationToken cancellationToken)
        {
            var chosen = request.Monitors!;
            if (chosen.Any(m => m is null) || chosen.Select(m => m.MonitorId).Distinct().Count() != chosen.Count)
            {
                return ServiceResult<StatusPageResponseModel>.Fail(ServiceError.BadRequest("Each monitor can be on a page only once."));
            }

            // Only monitors of this workspace can be shown.
            var ids = chosen.Select(m => m.MonitorId).ToArray();
            var owned = await _context.Monitors
                .CountAsync(m => m.WorkspaceId == page.WorkspaceId && ids.Contains(m.Id), cancellationToken);
            if (owned != ids.Length)
            {
                return ServiceResult<StatusPageResponseModel>.Fail(ServiceError.NotFound("Monitor not found."));
            }

            if (await _context.StatusPages.AnyAsync(p => p.Slug == request.Slug && p.Id != page.Id, cancellationToken))
            {
                return ServiceResult<StatusPageResponseModel>.Fail(AddressTaken);
            }

            page.Title = request.Title.Trim();
            page.Slug = request.Slug;
            page.IsPublic = request.IsPublic;

            foreach (var removed in page.StatusPageMonitors.Where(s => !ids.Contains(s.MonitorId)).ToList())
            {
                page.StatusPageMonitors.Remove(removed);
            }

            for (var order = 0; order < chosen.Count; order++)
            {
                var item = page.StatusPageMonitors.FirstOrDefault(s => s.MonitorId == chosen[order].MonitorId);
                if (item is null)
                {
                    item = new StatusPageMonitor { StatusPageId = page.Id, MonitorId = chosen[order].MonitorId };
                    page.StatusPageMonitors.Add(item);
                }

                var displayName = chosen[order].DisplayName?.Trim();
                item.DisplayName = string.IsNullOrEmpty(displayName) ? null : displayName;
                item.SortOrder = order;
            }

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.IsDuplicateSlug())
            {
                // Someone else took the address between the check above and the save.
                return ServiceResult<StatusPageResponseModel>.Fail(AddressTaken);
            }

            return ServiceResult<StatusPageResponseModel>.Ok(ToResponse(page));
        }

        private static StatusPageResponseModel ToResponse(StatusPage page)
        {
            return new StatusPageResponseModel
            {
                Id = page.Id,
                Title = page.Title!,
                Slug = page.Slug!,
                IsPublic = page.IsPublic,
                Monitors = page.StatusPageMonitors
                    .OrderBy(s => s.SortOrder)
                    .Select(s => new StatusPageMonitorModel { MonitorId = s.MonitorId, DisplayName = s.DisplayName })
                    .ToList(),
                CreatedAt = page.CreatedAt
            };
        }
    }
}
