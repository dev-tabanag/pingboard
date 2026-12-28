using API.Authorization;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using API.Hubs;
using API.Services;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using API.Workers;
using DataAccess;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

// PostgreSQL via EF Core. The connection string comes from appsettings.Development.json locally
// and from the ConnectionStrings__DefaultConnection environment variable in Docker/production.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT settings. Validated when the app starts, so a missing secret key stops the app right away.
builder.Services.AddOptions<JwtSettings>()
    .Bind(builder.Configuration.GetSection(JwtSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// SMTP (for emails) and the web app's address (for links in emails).
builder.Services.AddOptions<SmtpSettings>().Bind(builder.Configuration.GetSection(SmtpSettings.SectionName));
builder.Services.AddOptions<FrontendSettings>()
    .Bind(builder.Configuration.GetSection(FrontendSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<PlanLimitSettings>().Bind(builder.Configuration.GetSection(PlanLimitSettings.SectionName));
builder.Services.AddOptions<MaintenanceWorkerSettings>()
    .Bind(builder.Configuration.GetSection(MaintenanceWorkerSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<MonitorWorkerSettings>()
    .Bind(builder.Configuration.GetSection(MonitorWorkerSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<AlertWorkerSettings>()
    .Bind(builder.Configuration.GetSection(AlertWorkerSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<EncryptionSettings>()
    .Bind(builder.Configuration.GetSection(EncryptionSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<BillingSettings>().Bind(builder.Configuration.GetSection(BillingSettings.SectionName));
builder.Services.AddOptions<StripeSettings>().Bind(builder.Configuration.GetSection(StripeSettings.SectionName));
builder.Services.AddOptions<GitHubSettings>().Bind(builder.Configuration.GetSection(GitHubSettings.SectionName));

// Services. They query ApplicationDbContext (DataAccess) directly.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IWorkspaceAccessService, WorkspaceAccessService>();
builder.Services.AddScoped<IWorkspaceService, WorkspaceService>();
builder.Services.AddScoped<IWorkspaceMemberService, WorkspaceMemberService>();
builder.Services.AddScoped<IInvitationService, InvitationService>();
builder.Services.AddScoped<IMonitorService, MonitorService>();
builder.Services.AddScoped<IMonitorCheckService, MonitorCheckService>();
builder.Services.AddScoped<IIncidentService, IncidentService>();
builder.Services.AddScoped<IDailyStatsService, DailyStatsService>();
builder.Services.AddScoped<IMonitorStatsService, MonitorStatsService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
// One checker for the whole app: it owns the shared HTTP clients.
builder.Services.AddSingleton<IMonitorCheckerService, MonitorCheckerService>();
builder.Services.AddHostedService<MonitorWorker>();
builder.Services.AddHostedService<MaintenanceWorker>();
builder.Services.AddScoped<IAlertChannelService, AlertChannelService>();
builder.Services.AddScoped<IMaintenanceWindowService, MaintenanceWindowService>();
builder.Services.AddScoped<IAlertDeliveryService, AlertDeliveryService>();
builder.Services.AddSingleton<IAlertWebhookSenderService, AlertWebhookSenderService>();
builder.Services.AddHttpClient<IStripeApiService, StripeApiService>();
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IStripeWebhookService, StripeWebhookService>();
builder.Services.AddHostedService<AlertWorker>();
builder.Services.AddSingleton<ISecretProtectorService, SecretProtectorService>();
builder.Services.AddScoped<IGitHubRepositoryService, GitHubRepositoryService>();
builder.Services.AddScoped<IGitHubWebhookService, GitHubWebhookService>();
builder.Services.AddScoped<IEmailSenderService, SmtpEmailSenderService>();
builder.Services.AddScoped<IStatusPageService, StatusPageService>();
builder.Services.AddScoped<IPublicStatusService, PublicStatusService>();
// Holds the public status pages for a few seconds.
builder.Services.AddMemoryCache();

// Live updates: the server pushes "this monitor changed" to the browsers of the workspace's members.
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();
builder.Services.AddScoped<ILiveUpdateService, LiveUpdateService>();

// Authentication: every request with "Authorization: Bearer <access token>" is checked against these rules.
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep claim names as written in the token ("sub" stays "sub").
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // Browsers can't set the Authorization header on a WebSocket, so SignalR sends the token in the query
        // string. It is only accepted there for the hubs, never for the normal API.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization(options =>
    options.AddPolicy(PlatformAdminRequirement.PolicyName, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new PlatformAdminRequirement())));
builder.Services.AddScoped<IAuthorizationHandler, PlatformAdminHandler>();
builder.Services.AddScoped<IAdminService, AdminService>();

// Unexpected errors (bugs, database down, ...) become a 500 ProblemDetails response.
// Expected failures (wrong password, not found, ...) are returned by services as a ServiceResult instead.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Swagger UI reads the OpenAPI document generated by MapOpenApi() above.
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "PingBoard API v1");
        options.RoutePrefix = "swagger"; // UI served at /swagger
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// A connection is closed when its access token expires; the web app then reconnects with a fresh one.
app.MapHub<LiveHub>(LiveHub.Path, options => options.CloseOnAuthenticationExpiration = true);

app.Run();
