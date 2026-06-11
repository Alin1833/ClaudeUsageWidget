using System.Net;
using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget.Tests;

public sealed class UsageClientTests
{
    // Real response captured 2026-06-11 (trimmed)
    private const string RealFixture = """
        {"five_hour":{"utilization":53.0,"resets_at":"2026-06-11T05:00:00.186559+00:00"},
         "seven_day":{"utilization":34.0,"resets_at":"2026-06-15T02:59:59.186578+00:00"},
         "seven_day_opus":null,"extra_usage":{"is_enabled":false}}
        """;

    private static UsageClient Client(FakeHandler handler) => new(new HttpClient(handler));

    [Fact]
    public async Task Fetch_RealShape_MapsSnapshot()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent(RealFixture) });

        var result = await Client(handler).FetchAsync("tok");

        Assert.Equal(UsageError.None, result.Error);
        Assert.Equal(53.0, result.Snapshot!.FiveHourPercent);
        Assert.Equal(DateTimeOffset.Parse("2026-06-11T05:00:00.186559+00:00"), result.Snapshot.FiveHourResetsAt);
        Assert.Equal(34.0, result.Snapshot.WeeklyPercent);
        Assert.Equal(DateTimeOffset.Parse("2026-06-15T02:59:59.186578+00:00"), result.Snapshot.WeeklyResetsAt);
    }

    [Fact]
    public async Task Fetch_SendsAuthAndBetaHeaders()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent(RealFixture) });

        await Client(handler).FetchAsync("my-token");

        var req = handler.Requests.Single();
        Assert.Equal("https://api.anthropic.com/api/oauth/usage", req.RequestUri!.ToString());
        Assert.Equal("Bearer my-token", req.Headers.Authorization!.ToString());
        Assert.Equal("oauth-2025-04-20", req.Headers.GetValues("anthropic-beta").Single());
    }

    [Fact]
    public async Task Fetch_NullWindow_TreatedAsZeroNotError()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent("""{"five_hour":null,"seven_day":{"utilization":10.0,"resets_at":"2026-06-15T02:59:59+00:00"}}""") });

        var result = await Client(handler).FetchAsync("tok");

        Assert.Equal(UsageError.None, result.Error);
        Assert.Equal(0, result.Snapshot!.FiveHourPercent);
        Assert.Equal(DateTimeOffset.MinValue, result.Snapshot.FiveHourResetsAt);
        Assert.Equal(10.0, result.Snapshot.WeeklyPercent);
    }

    [Fact]
    public async Task Fetch_401_ReturnsUnauthorized()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        Assert.Equal(UsageError.Unauthorized, (await Client(handler).FetchAsync("tok")).Error);
    }

    [Fact]
    public async Task Fetch_500_ReturnsNetworkError()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        Assert.Equal(UsageError.NetworkError, (await Client(handler).FetchAsync("tok")).Error);
    }

    [Fact]
    public async Task Fetch_ConnectionFailure_ReturnsNetworkError()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("no internet"));
        Assert.Equal(UsageError.NetworkError, (await Client(handler).FetchAsync("tok")).Error);
    }

    [Fact]
    public async Task Fetch_NonJsonBody_ReturnsUnexpectedFormat()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent("<html>maintenance</html>") });
        Assert.Equal(UsageError.UnexpectedFormat, (await Client(handler).FetchAsync("tok")).Error);
    }
}
