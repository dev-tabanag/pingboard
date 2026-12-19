namespace API.Services.Interfaces
{
    // Encrypts secrets before they are stored, and reads them back.
    public interface ISecretProtectorService
    {
        string Protect(string plainText);

        string Unprotect(string protectedText);
    }
}
