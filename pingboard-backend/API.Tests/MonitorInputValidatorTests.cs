using System.Net;
using API.Utilities;

namespace API.Tests;

public class MonitorInputValidatorTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com/health?x=1")]
    [InlineData("https://sub.example.co.uk:8443/path")]
    public void PublicUrls_AreAccepted(string url) =>
        Assert.Null(MonitorInputValidator.ValidateUrl(url, allowInternal: false, out _));

    [Theory]
    [InlineData("http://localhost")]
    [InlineData("http://127.0.0.1")]
    [InlineData("http://2130706433")]
    [InlineData("http://10.0.0.5")]
    [InlineData("http://192.168.1.1")]
    [InlineData("http://172.16.0.1")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("http://[::1]/")]
    [InlineData("http://intranet")]
    [InlineData("http://printer.local")]
    [InlineData("http://db.internal")]
    public void InternalUrls_AreRefused(string url) =>
        Assert.NotNull(MonitorInputValidator.ValidateUrl(url, allowInternal: false, out _));

    [Fact]
    public void InternalUrls_AreAllowedInDevelopment() =>
        Assert.Null(MonitorInputValidator.ValidateUrl("http://localhost:3000", allowInternal: true, out _));

    [Theory]
    [InlineData("ftp://example.com")]
    [InlineData("file:///etc/passwd")]
    [InlineData("not a url")]
    [InlineData("https://user:pass@example.com")]
    public void BadSchemesAndShapes_AreRefused(string url) =>
        Assert.NotNull(MonitorInputValidator.ValidateUrl(url, allowInternal: true, out _));

    [Theory]
    [InlineData("10.1.2.3", true)]
    [InlineData("100.64.0.1", true)]
    [InlineData("172.31.255.255", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("8.8.8.8", false)]
    [InlineData("::ffff:127.0.0.1", true)]
    [InlineData("fd00::1", true)]
    [InlineData("2606:4700::1111", false)]
    public void InternalAddresses_AreRecognised(string ip, bool expected) =>
        Assert.Equal(expected, MonitorInputValidator.IsInternalAddress(IPAddress.Parse(ip)));

    [Fact]
    public void Headers_RejectInjectionAndForbiddenNames()
    {
        Assert.Null(MonitorInputValidator.ValidateHeaders(new() { ["Authorization"] = "Bearer x" }));
        Assert.NotNull(MonitorInputValidator.ValidateHeaders(new() { ["Host"] = "evil" }));
        Assert.NotNull(MonitorInputValidator.ValidateHeaders(new() { ["X-A"] = "a\r\nX-B: b" }));
        Assert.NotNull(MonitorInputValidator.ValidateHeaders(new() { ["bad name"] = "x" }));
    }

    [Fact]
    public void Email_IsTrimmedAndLowercased() =>
        Assert.Equal("a@b.com", EmailNormalizer.Normalize("  A@B.Com "));
}
