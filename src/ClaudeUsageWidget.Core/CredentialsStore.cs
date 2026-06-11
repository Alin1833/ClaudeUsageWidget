using System.Text.Json;
using System.Text.Json.Nodes;

namespace ClaudeUsageWidget.Core;

public sealed class CredentialsStore
{
    private readonly string _path;

    public CredentialsStore(string path) => _path = path;

    public CredentialsResult Read()
    {
        if (!File.Exists(_path))
            return new CredentialsResult(null, CredentialsError.FileNotFound);
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(_path));
            var oauth = root?["claudeAiOauth"];
            var access = (string?)oauth?["accessToken"];
            var refresh = (string?)oauth?["refreshToken"];
            var expiresMs = (long?)oauth?["expiresAt"];
            if (access is null || refresh is null || expiresMs is null)
                return new CredentialsResult(null, CredentialsError.ParseError);
            return new CredentialsResult(new OAuthCredentials(
                access, refresh,
                DateTimeOffset.FromUnixTimeMilliseconds(expiresMs.Value),
                (string?)oauth?["subscriptionType"]), CredentialsError.None);
        }
        catch (JsonException)
        {
            return new CredentialsResult(null, CredentialsError.ParseError);
        }
    }

    public void Save(OAuthCredentials updated)
    {
        var root = JsonNode.Parse(File.ReadAllText(_path)) ?? new JsonObject();
        if (root["claudeAiOauth"] is not JsonObject oauth)
        {
            oauth = new JsonObject();
            root["claudeAiOauth"] = oauth;
        }
        oauth["accessToken"] = updated.AccessToken;
        oauth["refreshToken"] = updated.RefreshToken;
        oauth["expiresAt"] = updated.ExpiresAt.ToUnixTimeMilliseconds();

        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, root.ToJsonString());
        File.Move(tmp, _path, overwrite: true);
    }
}
