using System.Net;
using System.Text.Json;
using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget.Tests;

public sealed class TokenRefresherTests
{
    private static readonly OAuthCredentials Current = new(
        "old-access", "old-refresh", DateTimeOffset.UtcNow.AddMinutes(-5), "pro");

    [Fact]
    public async Task Refresh_Success_ReturnsNewCredentials()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {"access_token":"new-access","refresh_token":"new-refresh","expires_in":18000}
                """)
        });

        var before = DateTimeOffset.UtcNow;
        var result = await new TokenRefresher(new HttpClient(handler)).RefreshAsync(Current);

        Assert.Equal(RefreshError.None, result.Error);
        Assert.Equal("new-access", result.Credentials!.AccessToken);
        Assert.Equal("new-refresh", result.Credentials.RefreshToken);
        Assert.InRange(result.Credentials.ExpiresAt,
            before.AddSeconds(18000), DateTimeOffset.UtcNow.AddSeconds(18000));
        Assert.Equal("pro", result.Credentials.SubscriptionType); // preserved
    }

    [Fact]
    public async Task Refresh_SendsCorrectRequest()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent("""{"access_token":"a","refresh_token":"r","expires_in":1}""") });

        await new TokenRefresher(new HttpClient(handler)).RefreshAsync(Current);

        var req = handler.Requests.Single();
        Assert.Equal("https://console.anthropic.com/v1/oauth/token", req.RequestUri!.ToString());
        var body = JsonDocument.Parse(await req.Content!.ReadAsStringAsync()).RootElement;
        Assert.Equal("refresh_token", body.GetProperty("grant_type").GetString());
        Assert.Equal("old-refresh", body.GetProperty("refresh_token").GetString());
        Assert.Equal("9d1c250a-e61b-44d9-88ed-5944d1962f5e", body.GetProperty("client_id").GetString());
    }

    [Fact]
    public async Task Refresh_Rejected_ReturnsRejected()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        { Content = new StringContent("""{"error":"invalid_grant"}""") });
        var result = await new TokenRefresher(new HttpClient(handler)).RefreshAsync(Current);
        Assert.Equal(RefreshError.Rejected, result.Error);
    }

    [Fact]
    public async Task Refresh_ConnectionFailure_ReturnsNetwork()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("offline"));
        var result = await new TokenRefresher(new HttpClient(handler)).RefreshAsync(Current);
        Assert.Equal(RefreshError.Network, result.Error);
    }
}
