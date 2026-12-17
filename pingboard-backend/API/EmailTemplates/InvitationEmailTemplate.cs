using System.Net;
using API.Utilities;

namespace API.EmailTemplates
{
    // The "you've been invited" email.
    public static class InvitationEmailTemplate
    {
        public static EmailMessage Create(
            string toEmail,
            string workspaceName,
            string inviterName,
            string role,
            string inviteUrl,
            int expiresInDays)
        {
            var subject = $"{inviterName} invited you to join {workspaceName} on PingBoard";
            var expiry = expiresInDays == 1 ? "1 day" : $"{expiresInDays} days";
            var roleDescription = role == "Admin"
                ? "Admins manage monitors, alerts and status pages, and can invite members."
                : "Members can see the workspace's monitors, incidents and deploys.";

            var html = EmailLayout.Render(new EmailContent(
                Subject: subject,
                Preheader: $"{inviterName} invited you to join {workspaceName} as {role}. The invitation expires in {expiry}.",
                Eyebrow: "You're invited",
                Headline: $"Join {workspaceName} on PingBoard",
                IntroHtml: $"<strong class=\"text-main\" style=\"color:#1b1a17;\">{WebUtility.HtmlEncode(inviterName)}</strong> invited you to monitor " +
                           "websites and APIs together. When something goes down, you&rsquo;ll see exactly which deploy likely caused it.",
                Details:
                [
                    new EmailDetail("Workspace", workspaceName),
                    new EmailDetail("Your role", role, roleDescription)
                ],
                Button: new EmailButton("Accept invitation", inviteUrl),
                ButtonNote: $"This invitation expires in {expiry}.",
                ShowLinkFallback: true,
                FooterText: $"This invitation was sent to {toEmail}. If you weren't expecting it, you can safely ignore this email — nothing happens unless you accept."));

            var text = $"""
{inviterName} invited you to join {workspaceName} on PingBoard as {role}.

{roleDescription}

Accept the invitation: {inviteUrl}

This invitation expires in {expiry}. It was sent to {toEmail}. If you weren't expecting it, you can ignore this email.
""";

            return new EmailMessage(toEmail, subject, html, text);
        }
    }
}
