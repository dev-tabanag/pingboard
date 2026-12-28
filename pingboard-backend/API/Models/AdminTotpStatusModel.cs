namespace API.Models
{
    public class AdminTotpStatusModel
    {
        // False until the admin has set up an authenticator app.
        public bool Enabled { get; set; }
    }
}
