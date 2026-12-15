using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    public interface IAuthService
    {
        Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

        Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

        // Swaps a valid refresh token for a new access token and a new refresh token (rotation).
        Task<ServiceResult<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);

        // Revokes the given refresh token. Does nothing if the token is unknown or already revoked.
        Task LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
    }
}
