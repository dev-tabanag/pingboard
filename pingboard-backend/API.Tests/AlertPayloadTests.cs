using System.Text.Json;
using API.Utilities;
using DataAccess.Enums;

namespace API.Tests;

public class AlertPayloadTests
{
    private static AlertPayload Alert(AlertEvent kind = AlertEvent.Down, string name = "API", string url = "https://example.com/health?token=secret") => new(
        kind, "Acme", name, url, "HTTP 500", new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc),
        kind == AlertEvent.Recovered ? new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc) : null,
        "https://app.example/incidents/1", "Deploy abc123");

    [Fact]
    public void Webhook_NeverContainsTheQueryString()
    {
        var json = AlertPayloadBuilder.BuildWebhookJson(Alert());

        Assert.DoesNotContain("secret", json);
        Assert.Equal("https://example.com/health", JsonDocument.Parse(json).RootElement.GetProperty("monitor").GetProperty("url").GetString());
    }

    [Theory]
    [InlineData(AlertEvent.Down, "monitor.down")]
    [InlineData(AlertEvent.Recovered, "monitor.recovered")]
    public void Webhook_NamesTheEvent(AlertEvent kind, string expected) =>
        Assert.Equal(expected, JsonDocument.Parse(AlertPayloadBuilder.BuildWebhookJson(Alert(kind))).RootElement.GetProperty("event").GetString());

    [Fact]
    public void Discord_BlocksMentionsAndLimitsLongText()
    {
        var json = AlertPayloadBuilder.BuildDiscordJson(Alert(name: "@everyone " + new string('x', 500)));
        var root = JsonDocument.Parse(json).RootElement;

        Assert.Empty(root.GetProperty("allowed_mentions").GetProperty("parse").EnumerateArray());
        var monitorField = root.GetProperty("embeds")[0].GetProperty("fields")[0].GetProperty("value").GetString()!;
        Assert.True(monitorField.Length <= 405);
    }
}
