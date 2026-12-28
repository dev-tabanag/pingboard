using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // Builds what a status page shows to its visitors.
    public interface IPublicStatusService
    {
        // For anonymous visitors. A page that doesn't exist and a private page are both "not found".
        Task<ServiceResult<PublicStatusPageModel>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

        // The same content for a page whether it is public or not (the preview). Not cached.
        // The caller must already have verified that the user may see the page's workspace.
        Task<PublicStatusPageModel?> BuildAsync(Guid statusPageId, CancellationToken cancellationToken = default);

        // Drops the cached copy of an address, so a changed or unpublished page is not served any longer.
        void Forget(string slug);
    }
}
