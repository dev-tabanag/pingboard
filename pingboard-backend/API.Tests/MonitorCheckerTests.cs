using System.Net;
using System.Text;
using API.Services;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace API.Tests;

public class MonitorCheckerTests : IDisposable
{
    private sealed class DevEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private readonly HttpListener _listener = new();
    private readonly string _prefix;
    private readonly MonitorCheckerService _checker = new(new DevEnvironment(), NullLogger<MonitorCheckerService>.Instance);
    private string _body = "";
    private int _status = 200;

    public MonitorCheckerTests()
    {
        var port = new Random().Next(20000, 40000);
        _prefix = $"http://localhost:{port}/";
        _listener.Prefixes.Add(_prefix);
        _listener.Start();
        _ = Task.Run(async () =>
        {
            while (_listener.IsListening)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    var bytes = Encoding.UTF8.GetBytes(_body);
                    context.Response.StatusCode = _status;
                    await context.Response.OutputStream.WriteAsync(bytes);
                    context.Response.Close();
                }
                catch
                {
                    return;
                }
            }
        });
    }

    public void Dispose()
    {
        _listener.Stop();
        _checker.Dispose();
    }

    private UptimeMonitor Monitor(string? keyword = null) => new()
    {
        Id = Guid.NewGuid(), Url = _prefix, Method = MonitorHttpMethod.Get, ExpectedStatusCode = 200, TimeoutSeconds = 5, ExpectedKeyword = keyword
    };

    [Fact]
    public async Task WithoutAKeyword_ThePageContentDoesNotMatter()
    {
        _body = "anything";

        var outcome = await _checker.CheckAsync(Monitor(), CancellationToken.None);

        Assert.True(outcome.IsUp);
    }

    [Fact]
    public async Task TheKeyword_IsFoundIgnoringCase()
    {
        _body = "<html><body>All Systems OPERATIONAL</body></html>";

        var outcome = await _checker.CheckAsync(Monitor("operational"), CancellationToken.None);

        Assert.True(outcome.IsUp);
        Assert.Equal(CheckErrorType.None, outcome.ErrorType);
    }

    [Fact]
    public async Task AMissingKeyword_FailsTheCheck()
    {
        _body = "<html><body>Maintenance page</body></html>";

        var outcome = await _checker.CheckAsync(Monitor("operational"), CancellationToken.None);

        Assert.False(outcome.IsUp);
        Assert.Equal(CheckErrorType.KeywordMissing, outcome.ErrorType);
        Assert.Contains("operational", outcome.ErrorMessage);
        Assert.Equal(200, outcome.StatusCode);
    }

    [Fact]
    public async Task TheStatusIsCheckedBeforeTheKeyword()
    {
        _body = "operational";
        _status = 500;

        var outcome = await _checker.CheckAsync(Monitor("operational"), CancellationToken.None);

        Assert.False(outcome.IsUp);
        Assert.Equal(CheckErrorType.UnexpectedStatus, outcome.ErrorType);
    }

    [Fact]
    public async Task AKeywordPastTheFirstMegabyte_IsNotSearched()
    {
        _body = new string('x', 1024 * 1024 + 100) + "needle";

        var outcome = await _checker.CheckAsync(Monitor("needle"), CancellationToken.None);

        Assert.Equal(CheckErrorType.KeywordMissing, outcome.ErrorType);
    }

    private static readonly DateTime Now = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Certificate_FarFromExpiry_IsFine() =>
        Assert.Null(MonitorCheckerService.DescribeExpiry(Now, Now.AddDays(60), 14));

    [Fact]
    public void Certificate_InsideTheWarningPeriod_Fails()
    {
        var message = MonitorCheckerService.DescribeExpiry(Now, Now.AddDays(5).AddHours(3), 14);

        Assert.Contains("expires in 6 days", message);
    }

    [Fact]
    public void Certificate_ExactlyOnTheLimit_Warns() =>
        Assert.NotNull(MonitorCheckerService.DescribeExpiry(Now, Now.AddDays(14), 14));

    [Fact]
    public void Certificate_ExpiringTomorrow_UsesTheSingular() =>
        Assert.Contains("expires in 1 day ", MonitorCheckerService.DescribeExpiry(Now, Now.AddHours(20), 14));

    [Fact]
    public void Certificate_AlreadyExpired_SaysSo() =>
        Assert.Contains("expired on 2026-02-28", MonitorCheckerService.DescribeExpiry(Now, Now.AddDays(-1), 14));
}
