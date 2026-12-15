namespace DataAccess.Exceptions
{
    // Thrown when saving a user would break the unique index on Users.Email.
    // This can happen even after an "email exists?" check if two requests race each other.
    public class DuplicateEmailException : Exception
    {
        public DuplicateEmailException(Exception innerException)
            : base("A user with this email already exists.", innerException)
        {
        }
    }
}
