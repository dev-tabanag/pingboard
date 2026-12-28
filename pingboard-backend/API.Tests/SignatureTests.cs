using System.Security.Cryptography;
using System.Text;
using API.Utilities;

namespace API.Tests;

public class SignatureTests
{
    private const string Secret = "whsec_test";
    private static readonly byte[] Body = Encoding.UTF8.GetBytes("{\"id\":\"evt_1\"}");
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static string StripeHeader(byte[] body, string secret, DateTimeOffset at)
    {
        var t = at.ToUnixTimeSeconds().ToString();
        var signed = Encoding.UTF8.GetBytes(t + ".").Concat(body).ToArray();
        var hex = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed)).ToLowerInvariant();
        return $"t={t},v1={hex}";
    }

    [Fact]
    public void Stripe_AcceptsAValidSignature() =>
        Assert.True(StripeSignature.IsValid(Body, Secret, StripeHeader(Body, Secret, Now), Now));

    [Fact]
    public void Stripe_RejectsAWrongSecret() =>
        Assert.False(StripeSignature.IsValid(Body, Secret, StripeHeader(Body, "other", Now), Now));

    [Fact]
    public void Stripe_RejectsATamperedBody() =>
        Assert.False(StripeSignature.IsValid(Encoding.UTF8.GetBytes("{\"id\":\"evt_2\"}"), Secret, StripeHeader(Body, Secret, Now), Now));

    [Fact]
    public void Stripe_RejectsAnOldTimestamp() =>
        Assert.False(StripeSignature.IsValid(Body, Secret, StripeHeader(Body, Secret, Now.AddMinutes(-6)), Now));

    [Fact]
    public void Stripe_AcceptsATimestampInsideTheTolerance() =>
        Assert.True(StripeSignature.IsValid(Body, Secret, StripeHeader(Body, Secret, Now.AddMinutes(-4)), Now));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("t=abc,v1=00")]
    [InlineData("t=1")]
    public void Stripe_RejectsMalformedHeaders(string? header) =>
        Assert.False(StripeSignature.IsValid(Body, Secret, header, Now));

    [Fact]
    public void Stripe_RejectsAnEmptySecret() =>
        Assert.False(StripeSignature.IsValid(Body, "", StripeHeader(Body, "", Now), Now));

    private static string GitHubHeader(byte[] body, string secret) =>
        "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body)).ToLowerInvariant();

    [Fact]
    public void GitHub_AcceptsAValidSignature() =>
        Assert.True(GitHubSignature.IsValid(Body, Secret, GitHubHeader(Body, Secret)));

    [Fact]
    public void GitHub_RejectsAWrongSecretAndMissingHeader()
    {
        Assert.False(GitHubSignature.IsValid(Body, Secret, GitHubHeader(Body, "other")));
        Assert.False(GitHubSignature.IsValid(Body, Secret, null));
        Assert.False(GitHubSignature.IsValid(Body, Secret, "md5=abc"));
    }
}
