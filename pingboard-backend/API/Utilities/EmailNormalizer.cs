namespace API.Utilities
{
    public static class EmailNormalizer
    {
        // Emails are stored trimmed and in lower case, because the unique index on Users.Email is case-sensitive.
        public static string Normalize(string email)
        {
            return email.Trim().ToLowerInvariant();
        }
    }
}
