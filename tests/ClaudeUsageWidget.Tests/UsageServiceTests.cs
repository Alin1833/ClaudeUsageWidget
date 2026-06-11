using System.Net;
using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget.Tests;

public sealed class UsageServiceTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"creds-{Guid.NewGuid():N}.json");

    public void Dispose() { if (File.Exists(_path)) File.Delete(_path); }

    private const string UsageBody = """
        {"five_hour":{"utilization":53.0,"resets_at":"2026-06-11T05:00:00+00:00"},
         "seven_day":{"utilization":34.0,"resets_at":"2026-06-15T02:59:59+00:00"}}
        """;
    private const string RefreshBody = """
        {"access_token":"fresh-access","refresh_token":"fresh-refresh","expires_in":18000}
        """;

    private void WriteCreds(DateTimeOffset expiresAt) => File.WriteAllText(_path, $$$"""
        {"claudeAiOauth":{"accessToken":"file-access","refreshToken":"file-refresh",
        "expiresAt":{{{expiresAt.ToUnixTimeMilliseconds()}}},"subscriptionType":"pro","rateLimitTier":"default"}}
        """);

    private UsageService Service(FakeHandler handler)
    {
        var http = new HttpClient(handler);
        return new UsageService(new CredentialsStore(_path), new TokenRefresher(http), new UsageClient(http));
    }

    private static FakeHandler Routing(
        Func<HttpRequestMessage, HttpResponseMessage>? usage = null,
        Func<HttpRequestMessage, HttpResponseMessage>? refresh = null)
        => new(req => req.RequestUri!.Host == "console.anthropic.com"
            ? (refresh ?? (_ => new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent(RefreshBody) }))(req)
            : (usage ?? (_ => new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent(UsageBody) }))(req));

    [Fact]
    public async Task FreshToken_FetchesUsage_WithoutRefreshing()
    {
        WriteCreds(DateTimeOffset.UtcNow.AddHours(4));
        var handler = Routing();

        var result = await Service(handler).GetUsageAsync();

        Assert.Equal(ServiceStatus.Ok, result.Status);
        Assert.Equal(53.0, result.Snapshot!.FiveHourPercent);
        Assert.Equal("pro", result.SubscriptionType);
        Assert.DoesNotContain(handler.Requests, r => r.RequestUri!.Host == "console.anthropic.com");
    }

    [Fact]
    public async Task ExpiredToken_Refreshes_SavesNewTokens_ThenFetches()
    {
        WriteCreds(DateTimeOffset.UtcNow.AddMinutes(-10));
        var handler = Routing();

        var result = await Service(handler).GetUsageAsync();

        Assert.Equal(ServiceStatus.Ok, result.Status);
        var saved = new CredentialsStore(_path).Read().Credentials!;
        Assert.Equal("fresh-access", saved.AccessToken);
        Assert.Equal("fresh-refresh", saved.RefreshToken);
        // usage call used the fresh token
        var usageReq = handler.Requests.Single(r => r.RequestUri!.Host == "api.anthropic.com");
        Assert.Equal("Bearer fresh-access", usageReq.Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task ExpiredToken_RefreshRejected_ReturnsAuthExpired()
    {
        WriteCreds(DateTimeOffset.UtcNow.AddMinutes(-10));
        var handler = Routing(refresh: _ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        { Content = new StringContent("""{"error":"invalid_grant"}""") });

        Assert.Equal(ServiceStatus.AuthExpired, (await Service(handler).GetUsageAsync()).Status);
    }

    [Fact]
    public async Task FreshTokenBut401_RetriesOnceAfterRefresh()
    {
        WriteCreds(DateTimeOffset.UtcNow.AddHours(4));
        var firstUsageCall = true;
        var handler = Routing(usage: _ =>
        {
            if (firstUsageCall) { firstUsageCall = false; return new HttpResponseMessage(HttpStatusCode.Unauthorized); }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(UsageBody) };
        });

        var result = await Service(handler).GetUsageAsync();

        Assert.Equal(ServiceStatus.Ok, result.Status);
        Assert.Equal(2, handler.Requests.Count(r => r.RequestUri!.Host == "api.anthropic.com"));
    }

    [Fact]
    public async Task MissingFile_ReturnsNotLoggedIn()
    {
        Assert.Equal(ServiceStatus.NotLoggedIn, (await Service(Routing()).GetUsageAsync()).Status);
    }

    [Fact]
    public async Task NetworkDown_ReturnsOffline()
    {
        WriteCreds(DateTimeOffset.UtcNow.AddHours(4));
        var handler = new FakeHandler(_ => throw new HttpRequestException("offline"));
        Assert.Equal(ServiceStatus.Offline, (await Service(handler).GetUsageAsync()).Status);
    }
}
