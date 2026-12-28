using API.Models;
using DataAccess.Entities;

namespace API.Utilities
{
    // Used by more than one service (sign-in and the users API), so it lives here instead of in a service.
    public static class UserMapper
    {
        // Maps a User entity to the model that is safe to return (no password hash).
        public static UserResponseModel ToResponse(User user)
        {
            return new UserResponseModel
            {
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName!,
                EmailVerified = user.EmailVerified,
                IsPlatformAdmin = user.IsPlatformAdmin,
                CreatedAt = user.CreatedAt
            };
        }
    }
}
