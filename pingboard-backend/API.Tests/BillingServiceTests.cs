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

public class BillingServiceTests
{
    private sealed class FakeAccess(ApplicationDbContext context, WorkspaceRole role) : IWorkspaceAccessService
    {
        public async Task<ServiceResult<WorkspaceMember>> GetMembershipAsync(Guid userId, Guid workspaceId, WorkspaceRole minimumRole = WorkspaceRole.Member, CancellationToken cancellationToken = default)
        {
            var workspace = await context.Workspaces.Include(w => w.Plan).FirstAsync(w => w.Id == workspaceId, cancellationToken);
            if (!role.IsAtLeast(minimumRole))
            {
                return ServiceResult<WorkspaceMember>.Fail(ServiceError.Forbidden("no"));
            }

            return ServiceResult<WorkspaceMember>.Ok(new WorkspaceMember { UserId = userId, WorkspaceId = workspaceId, Role = role, Workspace = workspace });
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static (BillingService Service, ApplicationDbContext Context, Guid WorkspaceId) Create(bool demo, string stripeKey = "", WorkspaceRole role = WorkspaceRole.Owner)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();

        var workspace = new Workspace { Id = Guid.NewGuid(), Name = "Acme", PlanId = PlanIds.Free, SubscriptionStatus = SubscriptionStatus.None, CreatedAt = DateTime.UtcNow };
        context.Workspaces.Add(workspace);
        context.SaveChanges();

        var service = new BillingService(
            context,
            new FakeAccess(context, role),
            null!,
            Options.Create(new StripeSettings { SecretKey = stripeKey }),
            Options.Create(new BillingSettings { DemoMode = demo }),
            new FixedClock(new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero)),
            Options.Create(new FrontendSettings()));

        return (service, context, workspace.Id);
    }

    [Fact]
    public async Task DemoSubscribe_MovesTheWorkspaceToThePaidPlan()
    {
        var (service, context, workspaceId) = Create(demo: true);

        var result = await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Pro);

        Assert.True(result.IsSuccess);
        var workspace = await context.Workspaces.FirstAsync(w => w.Id == workspaceId);
        Assert.Equal(PlanIds.Pro, workspace.PlanId);
        Assert.Equal(SubscriptionStatus.Active, workspace.SubscriptionStatus);
        Assert.StartsWith("demo_", workspace.StripeSubscriptionId);
        Assert.Equal(new DateTime(2026, 3, 31, 0, 0, 0, DateTimeKind.Utc), workspace.CurrentPeriodEnd);
        Assert.Single(context.AuditLogs, a => a.Action == "billing.demo_subscribed");
    }

    [Fact]
    public async Task DemoSubscribe_CanSwitchBetweenPaidPlans()
    {
        var (service, context, workspaceId) = Create(demo: true);
        await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Pro);

        var result = await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Business);

        Assert.True(result.IsSuccess);
        Assert.Equal(PlanIds.Business, (await context.Workspaces.FirstAsync(w => w.Id == workspaceId)).PlanId);
    }

    [Fact]
    public async Task DemoSubscribe_RefusesTheFreePlan()
    {
        var (service, _, workspaceId) = Create(demo: true);

        var result = await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Free);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task DemoSubscribe_NeedsTheOwner()
    {
        var (service, context, workspaceId) = Create(demo: true, role: WorkspaceRole.Admin);

        var result = await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Pro);

        Assert.False(result.IsSuccess);
        Assert.Equal(PlanIds.Free, (await context.Workspaces.FirstAsync()).PlanId);
    }

    [Fact]
    public async Task DemoSubscribe_IsOffWithoutDemoMode()
    {
        var (service, context, workspaceId) = Create(demo: false);

        var result = await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Pro);

        Assert.False(result.IsSuccess);
        Assert.Equal(PlanIds.Free, (await context.Workspaces.FirstAsync()).PlanId);
    }

    [Fact]
    public async Task DemoSubscribe_IsOffWhenStripeIsConfigured()
    {
        // A real server must never hand out paid plans for free, even if DemoMode was left on.
        var (service, context, workspaceId) = Create(demo: true, stripeKey: "sk_test_x");

        var result = await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Pro);

        Assert.False(result.IsSuccess);
        Assert.Equal(PlanIds.Free, (await context.Workspaces.FirstAsync()).PlanId);
    }

    [Fact]
    public async Task DemoSubscribe_NeverTouchesARealStripeSubscription()
    {
        var (service, context, workspaceId) = Create(demo: true);
        var workspace = await context.Workspaces.FirstAsync();
        workspace.StripeSubscriptionId = "sub_real123";
        workspace.PlanId = PlanIds.Pro;
        await context.SaveChangesAsync();

        var result = await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Business);

        Assert.False(result.IsSuccess);
        Assert.Equal(PlanIds.Pro, (await context.Workspaces.FirstAsync()).PlanId);
    }

    [Fact]
    public async Task DemoCancel_GoesBackToFree_AndOnlyOnce()
    {
        var (service, context, workspaceId) = Create(demo: true);
        await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Pro);

        var first = await service.DemoCancelAsync(Guid.NewGuid(), workspaceId);
        var second = await service.DemoCancelAsync(Guid.NewGuid(), workspaceId);

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);
        var workspace = await context.Workspaces.FirstAsync();
        Assert.Equal(PlanIds.Free, workspace.PlanId);
        Assert.Null(workspace.StripeSubscriptionId);
        Assert.Equal(SubscriptionStatus.Canceled, workspace.SubscriptionStatus);
    }

    [Fact]
    public async Task Get_ReportsDemoAndWhichPlansCanBeBought()
    {
        var (service, _, workspaceId) = Create(demo: true);

        var result = await service.GetAsync(Guid.NewGuid(), workspaceId);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.IsDemo);
        Assert.True(result.Value.IsConfigured);
        Assert.All(result.Value.Plans, plan => Assert.Equal(plan.PriceMonthly > 0, plan.CanSubscribe));
    }

    [Fact]
    public async Task DemoSubscribe_WritesAnInvoice()
    {
        var (service, context, workspaceId) = Create(demo: true);

        await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Pro);

        var invoice = Assert.Single(context.Invoices);
        Assert.Equal("Pro", invoice.PlanName);
        Assert.True(invoice.Amount > 0);
        Assert.StartsWith("DEMO-", invoice.Number);
        Assert.True(invoice.IsDemo);
        var list = await service.GetInvoicesAsync(Guid.NewGuid(), workspaceId);
        Assert.Single(list.Value!);
    }

    [Fact]
    public async Task Invoices_AreHiddenFromMembers()
    {
        var (service, _, workspaceId) = Create(demo: true, role: WorkspaceRole.Member);

        Assert.False((await service.GetInvoicesAsync(Guid.NewGuid(), workspaceId)).IsSuccess);
    }

    [Fact]
    public async Task Trial_GivesProForFourteenDays_OnlyOnce()
    {
        var (service, context, workspaceId) = Create(demo: true);

        var first = await service.DemoStartTrialAsync(Guid.NewGuid(), workspaceId);

        Assert.True(first.IsSuccess);
        Assert.Equal(14, first.Value!.TrialDays);
        Assert.Equal(new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc), first.Value.TrialEndsAt);
        Assert.False(first.Value.CanStartTrial);
        var workspace = await context.Workspaces.FirstAsync();
        Assert.Equal(PlanIds.Pro, workspace.PlanId);
        Assert.Equal(SubscriptionStatus.Trialing, workspace.SubscriptionStatus);

        // Cancelling the trial goes back to Free, and a second trial is refused.
        Assert.True((await service.DemoCancelAsync(Guid.NewGuid(), workspaceId)).IsSuccess);
        Assert.Equal(PlanIds.Free, (await context.Workspaces.FirstAsync()).PlanId);
        Assert.False((await service.DemoStartTrialAsync(Guid.NewGuid(), workspaceId)).IsSuccess);
    }

    [Fact]
    public async Task Trial_IsRefusedOnAPaidPlanAndWithoutDemoMode()
    {
        var (service, context, workspaceId) = Create(demo: true);
        await service.DemoSubscribeAsync(Guid.NewGuid(), workspaceId, PlanIds.Pro);
        Assert.False((await service.DemoStartTrialAsync(Guid.NewGuid(), workspaceId)).IsSuccess);

        var (off, _, offId) = Create(demo: false);
        Assert.False((await off.DemoStartTrialAsync(Guid.NewGuid(), offId)).IsSuccess);
        Assert.Equal(PlanIds.Pro, (await context.Workspaces.FirstAsync()).PlanId);
    }

    [Fact]
    public async Task ExpireTrials_MovesRunOutTrialsBackToFree()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var now = new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc);
        Workspace Trial(DateTime ends, string? sub = null) => new() { Id = Guid.NewGuid(), Name = "w", PlanId = PlanIds.Pro, SubscriptionStatus = SubscriptionStatus.Trialing, TrialEndsAt = ends, StripeSubscriptionId = sub, CreatedAt = now };
        var over = Trial(now.AddDays(-1));
        var running = Trial(now.AddDays(3));
        var converted = Trial(now.AddDays(-1), "demo_sub_x");
        context.Workspaces.AddRange(over, running, converted);
        await context.SaveChangesAsync();

        var maintenance = new MaintenanceService(context, new FixedClock(new DateTimeOffset(now)));
        var ended = await maintenance.ExpireTrialsAsync();

        Assert.Equal(1, ended);
        Assert.Equal(PlanIds.Free, (await context.Workspaces.FindAsync(over.Id))!.PlanId);
        Assert.Equal(PlanIds.Pro, (await context.Workspaces.FindAsync(running.Id))!.PlanId);
        Assert.Equal(PlanIds.Pro, (await context.Workspaces.FindAsync(converted.Id))!.PlanId);
    }
}
