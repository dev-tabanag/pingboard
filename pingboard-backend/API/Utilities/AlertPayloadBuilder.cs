using System.Text.Json;
using System.Text.Json.Nodes;
using DataAccess.Enums;

namespace API.Utilities
{
    // What PingBoard says to a webhook or a Discord channel about an incident.
    public record AlertPayload(
        AlertEvent Event,
        string WorkspaceName,
        string MonitorName,
        string MonitorUrl,
        string Error,
        DateTime StartedAt,
        DateTime? ResolvedAt,
        string IncidentUrl,
        string? LikelyCause);

    public static class AlertPayloadBuilder
    {
        private const int Red = 0xE5484D;
        private const int Green = 0x30A46C;
        private const int Blue = 0x3E63DD;

        // The JSON a generic webhook receives.
        public static string BuildWebhookJson(AlertPayload alert)
        {
            var body = new JsonObject
            {
                ["event"] = alert.Event == AlertEvent.Down ? "monitor.down" : "monitor.recovered",
                ["workspace"] = alert.WorkspaceName,
                ["monitor"] = new JsonObject
                {
                    ["name"] = alert.MonitorName,
                    ["url"] = WithoutQuery(alert.MonitorUrl)
                },
                ["error"] = alert.Error,
                ["startedAt"] = alert.StartedAt.ToString("O"),
                ["resolvedAt"] = alert.ResolvedAt?.ToString("O"),
                ["incidentUrl"] = alert.IncidentUrl,
                ["likelyCause"] = alert.LikelyCause
            };
            return body.ToJsonString();
        }

        // A Discord webhook message with one embed.
        public static string BuildDiscordJson(AlertPayload alert) => BuildDiscordJson(
            alert.Event == AlertEvent.Down ? $"{alert.MonitorName} is down" : $"{alert.MonitorName} is back up",
            alert.Event == AlertEvent.Down ? Red : Green,
            alert);

        // A Slack incoming-webhook message: one coloured attachment.
        public static string BuildSlackJson(AlertPayload alert)
        {
            var down = alert.Event == AlertEvent.Down;
            var fields = new JsonArray
            {
                SlackField("Monitor", $"{SlackText(Limit(alert.MonitorName, 200))}\n{SlackText(Limit(WithoutQuery(alert.MonitorUrl), 200))}"),
                SlackField(down ? "What happened" : "What had happened", SlackText(Limit(alert.Error, 900))),
                SlackField("Down since", alert.StartedAt.ToString("yyyy-MM-dd HH:mm 'UTC'"))
            };
            if (alert.ResolvedAt is not null)
            {
                fields.Add(SlackField("Recovered", alert.ResolvedAt.Value.ToString("yyyy-MM-dd HH:mm 'UTC'")));
            }
            if (alert.LikelyCause is not null)
            {
                fields.Add(SlackField("Likely cause", SlackText(Limit(alert.LikelyCause, 900))));
            }

            return new JsonObject
            {
                ["text"] = SlackText(down ? $"{Limit(alert.MonitorName, 200)} is down" : $"{Limit(alert.MonitorName, 200)} is back up"),
                ["attachments"] = new JsonArray(new JsonObject
                {
                    ["color"] = down ? "#E5484D" : "#30A46C",
                    ["title"] = SlackText(Limit(alert.WorkspaceName, 200)),
                    ["title_link"] = alert.IncidentUrl,
                    ["fields"] = fields
                })
            }.ToJsonString();
        }

        public static string BuildTestSlackJson(string workspaceName) =>
            new JsonObject
            {
                ["text"] = "Test alert from PingBoard",
                ["attachments"] = new JsonArray(new JsonObject
                {
                    ["color"] = "#3E63DD",
                    ["text"] = SlackText($"Alerts for {Limit(workspaceName, 200)} will arrive in this channel.")
                })
            }.ToJsonString();

        public static string BuildTestWebhookJson(string workspaceName) =>
            new JsonObject
            {
                ["event"] = "test",
                ["workspace"] = workspaceName,
                ["message"] = "This is a test alert from PingBoard."
            }.ToJsonString();

        public static string BuildTestDiscordJson(string workspaceName) =>
            new JsonObject
            {
                ["username"] = "PingBoard",
                ["embeds"] = new JsonArray(new JsonObject
                {
                    ["title"] = "Test alert",
                    ["description"] = $"Alerts for {Limit(workspaceName, 200)} will arrive in this channel.",
                    ["color"] = Blue
                })
            }.ToJsonString();

        private static string BuildDiscordJson(string title, int color, AlertPayload alert)
        {
            var fields = new JsonArray
            {
                Field("Monitor", $"{Limit(alert.MonitorName, 200)}\n{Limit(WithoutQuery(alert.MonitorUrl), 200)}"),
                Field(alert.Event == AlertEvent.Down ? "What happened" : "What had happened", Limit(alert.Error, 900)),
                Field("Down since", alert.StartedAt.ToString("yyyy-MM-dd HH:mm 'UTC'"))
            };
            if (alert.ResolvedAt is not null)
            {
                fields.Add(Field("Recovered", alert.ResolvedAt.Value.ToString("yyyy-MM-dd HH:mm 'UTC'")));
            }
            if (alert.LikelyCause is not null)
            {
                fields.Add(Field("Likely cause", Limit(alert.LikelyCause, 900)));
            }

            var body = new JsonObject
            {
                ["username"] = "PingBoard",
                // No mentions: monitor names are user input.
                ["allowed_mentions"] = new JsonObject { ["parse"] = new JsonArray() },
                ["embeds"] = new JsonArray(new JsonObject
                {
                    ["title"] = Limit(title, 250),
                    ["url"] = alert.IncidentUrl,
                    ["color"] = color,
                    ["description"] = Limit(alert.WorkspaceName, 200),
                    ["fields"] = fields
                })
            };
            return body.ToJsonString(new JsonSerializerOptions());
        }

        private static JsonObject SlackField(string title, string value) => new()
        {
            ["title"] = title,
            ["value"] = string.IsNullOrWhiteSpace(value) ? "-" : value,
            ["short"] = false
        };

        // Slack reads <...> as links and mentions, so user text must not contain them raw.
        private static string SlackText(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

        private static JsonObject Field(string name, string value) => new()
        {
            ["name"] = name,
            ["value"] = string.IsNullOrWhiteSpace(value) ? "-" : value,
            ["inline"] = false
        };

        private static string Limit(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";

        // Query strings often carry tokens, so they are never sent on.
        private static string WithoutQuery(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Path) : url;
    }
}
