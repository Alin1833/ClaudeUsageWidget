using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ClaudeUsageWidget.Core;

public sealed record UsageSnapshot(
    double FiveHourPercent,
    DateTimeOffset FiveHourResetsAt,
    double WeeklyPercent,
    DateTimeOffset WeeklyResetsAt,
    DateTimeOffset FetchedAt);

public enum UsageError { None, Unauthorized, NetworkError, UnexpectedFormat }

public sealed record UsageResult(UsageSnapshot? Snapshot, UsageError Error);

public sealed class UsageClient
{
    private const string Endpoint = "https://api.anthropic.com/api/oauth/usage";
    private readonly HttpClient _http;

    public UsageClient(HttpClient http) => _http = http;

    public async Task<UsageResult> FetchAsync(string accessToken, CancellationToken ct = default)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, Endpoint);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            req.Headers.Add("anthropic-beta", "oauth-2025-04-20");
            using var resp = await _http.SendAsync(req, ct);

            if (resp.StatusCode == HttpStatusCode.Unauthorized)
                return new UsageResult(null, UsageError.Unauthorized);
            if (!resp.IsSuccessStatusCode)
                return new UsageResult(null, UsageError.NetworkError);

            var body = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(body);
            var (fivePct, fiveReset) = ReadWindow(doc.RootElement, "five_hour");
            var (weekPct, weekReset) = ReadWindow(doc.RootElement, "seven_day");
            return new UsageResult(new UsageSnapshot(
                fivePct, fiveReset, weekPct, weekReset, DateTimeOffset.UtcNow), UsageError.None);
        }
        catch (HttpRequestException) { return new UsageResult(null, UsageError.NetworkError); }
        catch (TaskCanceledException) { return new UsageResult(null, UsageError.NetworkError); }
        catch (JsonException) { return new UsageResult(null, UsageError.UnexpectedFormat); }
    }

    private static (double Percent, DateTimeOffset ResetsAt) ReadWindow(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Object)
            return (0, DateTimeOffset.MinValue);
        double pct = el.TryGetProperty("utilization", out var u) && u.ValueKind == JsonValueKind.Number
            ? u.GetDouble() : 0;
        var resets = el.TryGetProperty("resets_at", out var r) && r.ValueKind == JsonValueKind.String
            ? r.GetDateTimeOffset() : DateTimeOffset.MinValue;
        return (pct, resets);
    }
}
