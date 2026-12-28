using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // The alert list of one workspace. Owners and Admins only.
    public interface IAlertChannelService
    {
        Task<ServiceResult<List<AlertChannelResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        Task<ServiceResult<AlertChannelResponseModel>> CreateAsync(Guid userId, Guid workspaceId, CreateAlertChannelRequestModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult<AlertChannelResponseModel>> SetActiveAsync(Guid userId, Guid workspaceId, Guid channelId, bool isActive, CancellationToken cancellationToken = default);

        // Sends a test message to a webhook or Discord channel.
        Task<ServiceResult> TestAsync(Guid userId, Guid workspaceId, Guid channelId, CancellationToken cancellationToken = default);

        Task<ServiceResult<QuietHoursModel>> GetQuietHoursAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        // Alerts raised during quiet hours wait until they end. Pass Enabled = false to switch them off.
        Task<ServiceResult<QuietHoursModel>> SetQuietHoursAsync(Guid userId, Guid workspaceId, QuietHoursModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid channelId, CancellationToken cancellationToken = default);
    }
}
