using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    public interface IAuthService
    {
        Task<ServiceResult<AuthResponseModel>> RegisterAsync(RegisterRequestModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult<AuthResponseModel>> LoginAsync(LoginRequestModel request, CancellationToken cancellationToken = default);

        // Swaps a valid refresh token for a new access token and a new refresh token (rotation).
        Task<ServiceResult<AuthResponseModel>> RefreshAsync(RefreshTokenRequestModel request, CancellationToken cancellationToken = default);

        // Revokes the given refresh token. Does nothing if the token is unknown or already revoked.
        Task LogoutAsync(RefreshTokenRequestModel request, CancellationToken cancellationToken = default);
    }
}
