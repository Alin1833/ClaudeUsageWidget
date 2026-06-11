namespace ClaudeUsageWidget.Core;

public enum ServiceStatus { Ok, Offline, AuthExpired, NotLoggedIn, FormatChanged }

public sealed record ServiceResult(UsageSnapshot? Snapshot, ServiceStatus Status, string? SubscriptionType = null);

public sealed class UsageService
{
    private static readonly TimeSpan ExpiryMargin = TimeSpan.FromMinutes(2);
    private readonly CredentialsStore _store;
    private readonly TokenRefresher _refresher;
    private readonly UsageClient _client;

    public UsageService(CredentialsStore store, TokenRefresher refresher, UsageClient client)
    {
        _store = store;
        _refresher = refresher;
        _client = client;
    }

    public async Task<ServiceResult> GetUsageAsync(CancellationToken ct = default)
    {
        var credsResult = _store.Read();
        if (credsResult.Error == CredentialsError.FileNotFound)
            return new ServiceResult(null, ServiceStatus.NotLoggedIn);
        if (credsResult.Error == CredentialsError.ParseError)
            return new ServiceResult(null, ServiceStatus.FormatChanged);
        var creds = credsResult.Credentials!;

        if (creds.ExpiresAt <= DateTimeOffset.UtcNow.Add(ExpiryMargin))
        {
            var (refreshed, status) = await RefreshAndSaveAsync(creds, ct);
            if (refreshed is null) return new ServiceResult(null, status);
            creds = refreshed;
        }

        var usage = await _client.FetchAsync(creds.AccessToken, ct);
        if (usage.Error == UsageError.Unauthorized)
        {
            var (refreshed, status) = await RefreshAndSaveAsync(creds, ct);
            if (refreshed is null) return new ServiceResult(null, status);
            creds = refreshed;
            usage = await _client.FetchAsync(creds.AccessToken, ct);
        }

        return usage.Error switch
        {
            UsageError.None => new ServiceResult(usage.Snapshot, ServiceStatus.Ok, creds.SubscriptionType),
            UsageError.NetworkError => new ServiceResult(null, ServiceStatus.Offline),
            UsageError.Unauthorized => new ServiceResult(null, ServiceStatus.AuthExpired),
            _ => new ServiceResult(null, ServiceStatus.FormatChanged)
        };
    }

    private async Task<(OAuthCredentials? Credentials, ServiceStatus Status)> RefreshAndSaveAsync(
        OAuthCredentials creds, CancellationToken ct)
    {
        var result = await _refresher.RefreshAsync(creds, ct);
        if (result.Error == RefreshError.Network)
            return (null, ServiceStatus.Offline);
        if (result.Error != RefreshError.None)
            return (null, ServiceStatus.AuthExpired);
        _store.Save(result.Credentials!);
        return (result.Credentials, ServiceStatus.Ok);
    }
}
