namespace ClaudeUsageWidget.Core;

public sealed record OAuthCredentials(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    string? SubscriptionType);

public enum CredentialsError { None, FileNotFound, ParseError }

public sealed record CredentialsResult(OAuthCredentials? Credentials, CredentialsError Error);
