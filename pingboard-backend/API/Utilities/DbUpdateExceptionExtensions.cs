using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace API.Utilities
{
    public static class DbUpdateExceptionExtensions
    {
        // Name of the unique index on Users.Email (created by UserConfiguration).
        private const string EmailIndexName = "IX_Users_Email";

        // Name of the unique index on StatusPages.Slug (created by StatusPageConfiguration).
        private const string SlugIndexName = "IX_StatusPages_Slug";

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

        // True if saving failed because another status page took the address in the meantime.
        public static bool IsDuplicateSlug(this DbUpdateException exception)
        {
            return exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: SlugIndexName
            };
        }
    }
}
