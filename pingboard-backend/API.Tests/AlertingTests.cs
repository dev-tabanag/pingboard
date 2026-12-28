using System.Text.Json;
using API.Models;
using API.Services;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Constants;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Tests;

public class QuietHoursTests
{
    private static DateTime Utc(int day, int hour, int minute = 0) => new(2026, 3, day, hour, minute, 0, DateTimeKind.Utc);

    [Fact]
    public void OutsideTheWindow_NothingWaits() =>
        Assert.Equal(Utc(10, 12), QuietHours.NextAllowed(Utc(10, 12), 22 * 60, 7 * 60, 0));

    [Fact]
    public void NoQuietHours_NothingWaits()
    {
        Assert.Equal(Utc(10, 3), QuietHours.NextAllowed(Utc(10, 3), null, null, 0));
        Assert.Equal(Utc(10, 3), QuietHours.NextAllowed(Utc(10, 3), 60, 60, 0));
    }

    [Fact]
    public void Overnight_BeforeMidnight_WaitsUntilNextMorning() =>
        Assert.Equal(Utc(11, 7), QuietHours.NextAllowed(Utc(10, 23, 30), 22 * 60, 7 * 60, 0));

    [Fact]
    public void Overnight_AfterMidnight_WaitsUntilThisMorning() =>
        Assert.Equal(Utc(10, 7), QuietHours.NextAllowed(Utc(10, 2), 22 * 60, 7 * 60, 0));

    [Fact]
    public void SameDayWindow_WaitsUntilItEnds() =>
        Assert.Equal(Utc(10, 14), QuietHours.NextAllowed(Utc(10, 13), 12 * 60, 14 * 60, 0));

    [Fact]
    public void TheWindowEnd_IsAlreadyOutside() =>
        Assert.Equal(Utc(10, 7), QuietHours.NextAllowed(Utc(10, 7), 22 * 60, 7 * 60, 0));

    [Fact]
    public void TheOffset_MovesTheWindowToTheWorkspacesTime()
    {
        // UTC+8: 16:00 UTC is midnight there, inside 22:00-07:00, and the window ends at 07:00 local = 23:00 UTC.
        Assert.Equal(Utc(10, 23), QuietHours.NextAllowed(Utc(10, 16), 22 * 60, 7 * 60, 480));
        // 07:00 UTC is 15:00 there: awake.
        Assert.Equal(Utc(10, 7), QuietHours.NextAllowed(Utc(10, 7), 22 * 60, 7 * 60, 480));
    }

    [Fact]
    public void NegativeOffset_AcrossTheDateLine()
    {
        // UTC-5: 03:00 UTC on the 10th is 22:00 on the 9th local, window ends 07:00 on the 10th local = 12:00 UTC.
        Assert.Equal(Utc(10, 12), QuietHours.NextAllowed(Utc(10, 3), 22 * 60, 7 * 60, -300));
    }
}

public class SlackPayloadTests
{
    private static AlertPayload Alert(string name = "API") => new(
        AlertEvent.Down, "Acme <!channel>", name, "https://example.com/?token=secret", "HTTP 500 <b>x</b> & more",
        new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc), null, "https://app.example/incidents/1", null);

    [Fact]
    public void Slack_EscapesMentionsAndMarkup_AndHidesTheQuery()
    {
        var json = AlertPayloadBuilder.BuildSlackJson(Alert("<!here> API"));

        Assert.DoesNotContain("<!here>", json.Replace("\\u003C", "<"));
        Assert.DoesNotContain("secret", json);
        var root = JsonDocument.Parse(json).RootElement;
        Assert.Contains("&lt;!here&gt;", root.GetProperty("text").GetString());
        Assert.Equal("#E5484D", root.GetProperty("attachments")[0].GetProperty("color").GetString());
    }

    [Fact]
    public void Slack_RecoveredIsGreen()
    {
        var alert = Alert() with { Event = AlertEvent.Recovered, ResolvedAt = new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc) };

        var root = JsonDocument.Parse(AlertPayloadBuilder.BuildSlackJson(alert)).RootElement;

        Assert.Equal("#30A46C", root.GetProperty("attachments")[0].GetProperty("color").GetString());
        Assert.Contains("back up", root.GetProperty("text").GetString());
    }
}

public class MaintenanceTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly DateTime Now = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);

    private static (MonitorCheckService Service, ApplicationDbContext Context, UptimeMonitor Monitor) Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = "w", PlanId = PlanIds.Free, CreatedAt = Now };
        var monitor = new UptimeMonitor
        {
            Id = Guid.NewGuid(), WorkspaceId = workspace.Id, Name = "m", Url = "https://example.com", Method = MonitorHttpMethod.Get,
            ExpectedStatusCode = 200, IntervalSeconds = 60, TimeoutSeconds = 10, IsActive = true, CurrentStatus = MonitorStatus.Up,
            NextCheckAt = Now, CreatedAt = Now
        };
        context.Workspaces.Add(workspace);
        context.Monitors.Add(monitor);
        context.SaveChanges();

        var service = new MonitorCheckService(context, new FixedClock(new DateTimeOffset(Now)), Options.Create(new MonitorWorkerSettings()));
        return (service, context, monitor);
    }

    private static readonly CheckOutcome Failure = new(false, 500, 100, CheckErrorType.UnexpectedStatus, "HTTP 500");
    private static readonly CheckOutcome Success = new(true, 200, 100, CheckErrorType.None, null);

    private static async Task FailTwiceAsync(MonitorCheckService service, Guid monitorId)
    {
        await service.RecordAsync(monitorId, Failure);
        await service.RecordAsync(monitorId, Failure);
    }

    [Fact]
    public async Task WithoutMaintenance_TwoFailuresOpenAnIncident()
    {
        var (service, context, monitor) = Create();

        await FailTwiceAsync(service, monitor.Id);

        Assert.Single(context.Incidents);
        Assert.Equal(MonitorStatus.Down, (await context.Monitors.FirstAsync()).CurrentStatus);
    }

    [Fact]
    public async Task DuringMaintenance_FailuresOpenNoIncident_AndAreNotStored()
    {
        var (service, context, monitor) = Create();
        context.MaintenanceWindows.Add(new MaintenanceWindow { Id = Guid.NewGuid(), WorkspaceId = monitor.WorkspaceId, Name = "x", StartsAt = Now.AddMinutes(-5), EndsAt = Now.AddMinutes(30), CreatedAt = Now });
        await context.SaveChangesAsync();

        await FailTwiceAsync(service, monitor.Id);
        await FailTwiceAsync(service, monitor.Id);

        Assert.Empty(context.Incidents);
        Assert.Empty(context.CheckResults);
        var saved = await context.Monitors.FirstAsync();
        Assert.Equal(MonitorStatus.Up, saved.CurrentStatus);
        Assert.Equal(0, saved.ConsecutiveFailures);
    }

    [Fact]
    public async Task DuringMaintenance_PassingChecksAreStoredNormally()
    {
        var (service, context, monitor) = Create();
        context.MaintenanceWindows.Add(new MaintenanceWindow { Id = Guid.NewGuid(), WorkspaceId = monitor.WorkspaceId, Name = "x", StartsAt = Now.AddMinutes(-5), EndsAt = Now.AddMinutes(30), CreatedAt = Now });
        await context.SaveChangesAsync();

        await service.RecordAsync(monitor.Id, Success);

        Assert.Single(context.CheckResults);
    }

    [Fact]
    public async Task AWindowForAnotherMonitor_OrInThePastOrFuture_DoesNotApply()
    {
        var (service, context, monitor) = Create();
        var other = Guid.NewGuid();
        context.MaintenanceWindows.AddRange(
            new MaintenanceWindow { Id = Guid.NewGuid(), WorkspaceId = monitor.WorkspaceId, MonitorId = other, Name = "other", StartsAt = Now.AddMinutes(-5), EndsAt = Now.AddMinutes(30), CreatedAt = Now },
            new MaintenanceWindow { Id = Guid.NewGuid(), WorkspaceId = monitor.WorkspaceId, Name = "past", StartsAt = Now.AddHours(-3), EndsAt = Now.AddHours(-1), CreatedAt = Now },
            new MaintenanceWindow { Id = Guid.NewGuid(), WorkspaceId = monitor.WorkspaceId, Name = "future", StartsAt = Now.AddHours(1), EndsAt = Now.AddHours(2), CreatedAt = Now },
            new MaintenanceWindow { Id = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), Name = "other workspace", StartsAt = Now.AddMinutes(-5), EndsAt = Now.AddMinutes(30), CreatedAt = Now });
        await context.SaveChangesAsync();

        await FailTwiceAsync(service, monitor.Id);

        Assert.Single(context.Incidents);
    }

    [Fact]
    public async Task AWindowForThisMonitor_Applies()
    {
        var (service, context, monitor) = Create();
        context.MaintenanceWindows.Add(new MaintenanceWindow { Id = Guid.NewGuid(), WorkspaceId = monitor.WorkspaceId, MonitorId = monitor.Id, Name = "mine", StartsAt = Now.AddMinutes(-5), EndsAt = Now.AddMinutes(30), CreatedAt = Now });
        await context.SaveChangesAsync();

        await FailTwiceAsync(service, monitor.Id);

        Assert.Empty(context.Incidents);
    }
}
