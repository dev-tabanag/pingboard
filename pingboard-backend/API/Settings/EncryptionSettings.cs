using System.ComponentModel.DataAnnotations;

namespace API.Settings
{
    // The key that encrypts secrets we must be able to read back, such as GitHub webhook secrets. (Passwords and
    // tokens are hashed instead.) Changing it makes the stored secrets unreadable.
    public class EncryptionSettings
    {
        public const string SectionName = "Encryption";

        // 32 random bytes, Base64. Never committed: appsettings.Development.json locally, Encryption__Key in production.
        [Required(ErrorMessage = "Set Encryption:Key (32 random bytes, Base64) in appsettings.Development.json or Encryption__Key.")]
        [Base64String]
        [Length(44, 44, ErrorMessage = "Encryption:Key must be 32 bytes, Base64 encoded (44 characters).")]
        public string Key { get; set; } = string.Empty;
    }
}
