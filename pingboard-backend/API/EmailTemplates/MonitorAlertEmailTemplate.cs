using System.Globalization;
using System.Net;
using API.Utilities;

namespace API.EmailTemplates
{
    // What the two alert emails say about an incident. ResolvedAt is null for the "down" email.
    public record MonitorAlert(
        string WorkspaceName,
        string MonitorName,
        string MonitorUrl,
        string Error,
        DateTime StartedAt,
        DateTime? ResolvedAt,
        string IncidentUrl,
        // The deploy suspected of causing the outage, as one line. Null when there is none.
        string? LikelyCause = null);

    // The "your monitor is down" and "your monitor recovered" emails.
    public static class MonitorAlertEmailTemplate
    {
        public static EmailMessage Create(string toEmail, MonitorAlert alert)
        {
            var isDown = alert.ResolvedAt is null;
            var name = OneLine(alert.MonitorName);
            var url = WithoutQuery(alert.MonitorUrl);
            var subject = isDown ? $"Down: {name}" : $"Recovered: {name}";
            var headline = isDown ? $"{name} is down" : $"{name} is back up";
            var summary = isDown
                ? "It failed two checks in a row."
                : $"It was down for {Describe(alert.ResolvedAt!.Value - alert.StartedAt)}.";
            var errorLabel = isDown ? "What happened" : "What had happened";

            List<EmailDetail> details =
            [
                new EmailDetail("Monitor", name, url),
                new EmailDetail(errorLabel, alert.Error),
                new EmailDetail("Down since", Format(alert.StartedAt))
            ];
            var causeLine = string.Empty;
            if (alert.LikelyCause is not null)
            {
                details.Add(new EmailDetail("Likely cause", OneLine(alert.LikelyCause)));
                causeLine = $"Likely cause: {OneLine(alert.LikelyCause)}";
            }

            var recoveredLine = string.Empty;
            if (!isDown)
            {
                details.Add(new EmailDetail("Recovered", Format(alert.ResolvedAt!.Value)));
                recoveredLine = $"Recovered: {Format(alert.ResolvedAt!.Value)}";
            }

            var footer = $"{toEmail} is on the alert list of {alert.WorkspaceName}. " +
                         "An owner or admin of the workspace can remove it on the Alerts page.";

            var html = EmailLayout.Render(new EmailContent(
                Subject: subject,
                Preheader: $"{headline}. {summary}",
                Eyebrow: isDown ? "Monitor down" : "Monitor recovered",
                Headline: headline,
                IntroHtml: WebUtility.HtmlEncode(summary),
                Details: details,
                Button: new EmailButton("View incident", alert.IncidentUrl),
                FooterText: footer));

            var text = $"""
{headline}. {summary}

Monitor: {name} ({url})
{errorLabel}: {alert.Error}
Down since: {Format(alert.StartedAt)}
{causeLine}
{recoveredLine}

View the incident: {alert.IncidentUrl}

{footer}
""";

            return new EmailMessage(toEmail, subject, html, text);
        }

        // Alerts can go to people outside the workspace, and query strings often hold keys.
        private static string WithoutQuery(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Path) : url;

        // A subject can't hold line breaks.
        private static string OneLine(string value) => value.ReplaceLineEndings(" ");

        private static string Format(DateTime utc) => utc.ToString("MMM d, yyyy HH:mm 'UTC'", CultureInfo.InvariantCulture);

        private static string Describe(TimeSpan duration)
        {
            if (duration.TotalMinutes < 1) return "less than a minute";
            if (duration.TotalHours < 1) return $"{(int)duration.TotalMinutes} min";
            if (duration.TotalDays < 1) return $"{(int)duration.TotalHours} h {duration.Minutes} min";
            return $"{(int)duration.TotalDays} d {duration.Hours} h";
        }
    }
}
