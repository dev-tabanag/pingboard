namespace API.Utilities
{
    // One email, ready to send. The text body is for mail apps that do not show HTML.
    public record EmailMessage(string To, string Subject, string HtmlBody, string TextBody);
}
