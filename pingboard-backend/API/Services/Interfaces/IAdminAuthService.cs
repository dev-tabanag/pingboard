using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // The extra sign-in for the admin area: a platform admin proves it with an authenticator code and gets a
    // short-lived admin token. Everything needs a normal signed-in platform admin first.
    public interface IAdminAuthService
    {
        Task<ServiceResult<AdminTotpStatusModel>> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default);

        // Makes a new secret (until it is confirmed with a code, the old state is unchanged). Refused once enabled.
        Task<ServiceResult<AdminTotpSetupModel>> BeginSetupAsync(Guid userId, CancellationToken cancellationToken = default);

        // Confirms the secret with a first code and turns two-factor on.
        Task<ServiceResult<AdminTokenResponseModel>> EnableAsync(Guid userId, string code, CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminTokenResponseModel>> CreateTokenAsync(Guid userId, string code, CancellationToken cancellationToken = default);
    }
}
