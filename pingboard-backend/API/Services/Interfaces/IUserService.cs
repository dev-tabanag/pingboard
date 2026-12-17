using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    public interface IUserService
    {
        // The requesting user plus the users they share a workspace with.
        Task<List<UserResponseModel>> GetAllAsync(Guid requesterId, CancellationToken cancellationToken = default);

        // Returns the user only if it is the requester or shares a workspace with them; otherwise a NotFound error.
        Task<ServiceResult<UserResponseModel>> GetByIdAsync(Guid requesterId, Guid userId, CancellationToken cancellationToken = default);

        Task<ServiceResult<UserResponseModel>> UpdateAsync(Guid userId, UpdateUserRequestModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordRequestModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(Guid userId, CancellationToken cancellationToken = default);
    }
}
