using DataAccess.Entities;

namespace API.Models
{
    public class UserResponseModel
    {
        public Guid Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public bool EmailVerified { get; set; }

        public DateTime CreatedAt { get; set; }

        // Maps a User entity to the model that is safe to return (no password hash).
        public static UserResponseModel FromEntity(User user)
        {
            return new UserResponseModel
            {
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName!,
                EmailVerified = user.EmailVerified,
                CreatedAt = user.CreatedAt
            };
        }
    }
}
