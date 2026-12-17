using System.Net;
using API.Utilities;

namespace API.EmailTemplates
{
    // Tells someone they were removed from a workspace, so they are not left wondering why it disappeared.
    public static class MemberRemovedEmailTemplate
    {
        public static EmailMessage Create(
            string toEmail,
            string workspaceName,
            string removedByName,
            string removedByEmail,
            string appUrl)
        {
            var subject = $"You were removed from {workspaceName} on PingBoard";

            var html = EmailLayout.Render(new EmailContent(
                Subject: subject,
                Preheader: $"{removedByName} removed you from {workspaceName}. You no longer have access to it.",
                Eyebrow: "Workspace access",
                Headline: $"You were removed from {workspaceName}",
                IntroHtml: $"<strong class=\"text-main\" style=\"color:#1b1a17;\">{WebUtility.HtmlEncode(removedByName)}</strong> removed you from " +
                           $"<strong class=\"text-main\" style=\"color:#1b1a17;\">{WebUtility.HtmlEncode(workspaceName)}</strong>. " +
                           "You no longer have access to its monitors, incidents and status pages.",
                Details:
                [
                    new EmailDetail("Workspace", workspaceName),
                    new EmailDetail("Removed by", removedByName, removedByEmail)
                ],
                Button: new EmailButton("Open PingBoard", appUrl),
                ButtonNote: "Your PingBoard account and your other workspaces are not affected.",
                FooterText: $"This email was sent to {toEmail}. If you think this was a mistake, contact {removedByName} ({removedByEmail}) " +
                            "or ask to be invited again."));

            var text = $"""
{removedByName} removed you from {workspaceName} on PingBoard. You no longer have access to its monitors, incidents and status pages.

Your PingBoard account and your other workspaces are not affected.

If you think this was a mistake, contact {removedByName} ({removedByEmail}) or ask to be invited again.

Open PingBoard: {appUrl}
""";

            return new EmailMessage(toEmail, subject, html, text);
        }
    }
}
