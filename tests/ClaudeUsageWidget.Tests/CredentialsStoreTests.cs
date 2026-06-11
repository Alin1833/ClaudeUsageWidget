using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget.Tests;

public sealed class CredentialsStoreTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"creds-{Guid.NewGuid():N}.json");

    public void Dispose() { if (File.Exists(_path)) File.Delete(_path); }

    private const string ValidJson = """
        {"claudeAiOauth":{"accessToken":"sk-ant-oat01-aaa","refreshToken":"sk-ant-ort01-bbb",
        "expiresAt":1781161258000,"scopes":["user:inference"],"subscriptionType":"pro","rateLimitTier":"default"}}
        """;

    [Fact]
    public void Read_ValidFile_ReturnsCredentials()
    {
        File.WriteAllText(_path, ValidJson);
        var result = new CredentialsStore(_path).Read();
        Assert.Equal(CredentialsError.None, result.Error);
        Assert.Equal("sk-ant-oat01-aaa", result.Credentials!.AccessToken);
        Assert.Equal("sk-ant-ort01-bbb", result.Credentials.RefreshToken);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1781161258000), result.Credentials.ExpiresAt);
        Assert.Equal("pro", result.Credentials.SubscriptionType);
    }

    [Fact]
    public void Read_MissingFile_ReturnsFileNotFound()
    {
        var result = new CredentialsStore(_path).Read();
        Assert.Equal(CredentialsError.FileNotFound, result.Error);
        Assert.Null(result.Credentials);
    }

    [Fact]
    public void Read_CorruptJson_ReturnsParseError()
    {
        File.WriteAllText(_path, "{not json!");
        Assert.Equal(CredentialsError.ParseError, new CredentialsStore(_path).Read().Error);
    }

    [Fact]
    public void Read_MissingOauthSection_ReturnsParseError()
    {
        File.WriteAllText(_path, """{"somethingElse":true}""");
        Assert.Equal(CredentialsError.ParseError, new CredentialsStore(_path).Read().Error);
    }

    [Fact]
    public void Save_UpdatesTokens_AndPreservesForeignFields()
    {
        File.WriteAllText(_path, ValidJson);
        var store = new CredentialsStore(_path);
        var updated = new OAuthCredentials("new-access", "new-refresh",
            DateTimeOffset.FromUnixTimeMilliseconds(1781200000000), "pro");

        store.Save(updated);

        var reread = store.Read();
        Assert.Equal("new-access", reread.Credentials!.AccessToken);
        Assert.Equal("new-refresh", reread.Credentials.RefreshToken);
        Assert.Equal(1781200000000, reread.Credentials.ExpiresAt.ToUnixTimeMilliseconds());
        // foreign fields survive a save round-trip
        var raw = File.ReadAllText(_path);
        Assert.Contains("rateLimitTier", raw);
        Assert.Contains("user:inference", raw);
    }

    [Fact]
    public void Save_LeavesNoTempFileBehind()
    {
        File.WriteAllText(_path, ValidJson);
        new CredentialsStore(_path).Save(new OAuthCredentials("a", "r", DateTimeOffset.UtcNow, "pro"));
        Assert.False(File.Exists(_path + ".tmp"));
    }
}
