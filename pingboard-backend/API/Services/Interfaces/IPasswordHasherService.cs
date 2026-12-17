using DataAccess.Entities;

namespace API.Services.Interfaces
{
    public interface IPasswordHasherService
    {
        // Returns a salted hash that is safe to store in User.PasswordHash.
        string HashPassword(User user, string password);

        bool VerifyPassword(User user, string passwordHash, string password);
    }
}
