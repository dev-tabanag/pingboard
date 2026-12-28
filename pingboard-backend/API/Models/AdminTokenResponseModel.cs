namespace API.Models
{
    public class AdminTokenResponseModel
    {
        public string AccessToken { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }
    }
}
