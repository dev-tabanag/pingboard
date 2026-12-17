namespace API.Models
{
    // Returned once, when an invitation is created. It is the only time the link exists in readable form
    // (the database only keeps a hash of the token), so the app can show it if the email could not be sent.
    public class CreatedInvitationResponseModel : InvitationResponseModel
    {
        public string InviteLink { get; set; } = string.Empty;

        // False if the SMTP server rejected the email or SMTP is not configured. The invitation still exists.
        public bool EmailSent { get; set; }
    }
}
