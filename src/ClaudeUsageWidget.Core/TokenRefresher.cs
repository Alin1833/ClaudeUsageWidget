using System.Text;
using System.Text.Json;

namespace ClaudeUsageWidget.Core;

public enum RefreshError { None, Rejected, Network, UnexpectedFormat }

public sealed record RefreshResult(OAuthCredentials? Credentials, RefreshError Error);

public sealed class TokenRefresher
{
    private const string Endpoint = "https://console.anthropic.com/v1/oauth/token";
    private const string ClientId = "9d1c250a-e61b-44d9-88ed-5944d1962f5e";
    private readonly HttpClient _http;

    public TokenRefresher(HttpClient http) => _http = http;

    public async Task<RefreshResult> RefreshAsync(OAuthCredentials current, CancellationToken ct = default)
    {
        var payload = JsonSerializer.Serialize(new
        {
            grant_type = "refresh_token",
            refresh_token = current.RefreshToken,
            client_id = ClientId
        });
        try
        {
            using var resp = await _http.PostAsync(Endpoint,
                new StringContent(payload, Encoding.UTF8, "application/json"), ct);
            if (!resp.IsSuccessStatusCode)
                return new RefreshResult(null, RefreshError.Rejected);

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var root = doc.RootElement;
            var access = root.GetProperty("access_token").GetString();
            if (access is null)
                return new RefreshResult(null, RefreshError.UnexpectedFormat);
            var refresh = root.TryGetProperty("refresh_token", out var rt)
                ? rt.GetString() ?? current.RefreshToken
                : current.RefreshToken;
            var expiresIn = root.GetProperty("expires_in").GetInt64();

            return new RefreshResult(current with
            {
                AccessToken = access,
                RefreshToken = refresh,
                ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresIn)
            }, RefreshError.None);
        }
        catch (HttpRequestException) { return new RefreshResult(null, RefreshError.Network); }
        catch (TaskCanceledException) { return new RefreshResult(null, RefreshError.Network); }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        { return new RefreshResult(null, RefreshError.UnexpectedFormat); }
    }
}
