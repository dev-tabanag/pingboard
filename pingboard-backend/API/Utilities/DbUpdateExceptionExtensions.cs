using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace API.Utilities
{
    public static class DbUpdateExceptionExtensions
    {
        // Name of the unique index on Users.Email (created by UserConfiguration).
        private const string EmailIndexName = "IX_Users_Email";

        // True if saving failed because the email is already taken. This can happen even after an
        // "email exists?" check if two requests race each other.
        public static bool IsDuplicateEmail(this DbUpdateException exception)
        {
            return exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: EmailIndexName
            };
        }
    }
}
