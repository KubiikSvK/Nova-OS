namespace Nova.Platform.Diagnostics;

/// <summary>
/// Redacts sensitive values from log properties so that secrets, authorization
/// headers and full environment dumps never reach structured log output.
/// </summary>
public static class Redactor
{
    private static readonly string[] SecretKeys =
    {
        "password", "passwd", "pwd", "secret", "apikey", "api-key", "api key",
        "accesstoken", "access-token", "access token", "refreshtoken", "refresh-token",
        "clientsecret", "client-secret", "connectionstring", "connection-string",
        "bearer", "token", "authorization", "cookie", "sessionid", "session-id",
        "privatekey", "private-key", "pem", "certificate", "cert"
    };

    private const string Redacted = "[REDACTED]";

    /// <summary>Redacts sensitive values in a dictionary of properties.</summary>
    public static IReadOnlyDictionary<string, string> Redact(IReadOnlyDictionary<string, string>? properties)
    {
        if (properties == null || properties.Count == 0)
        {
            return new Dictionary<string, string>(0);
        }

        var redacted = new Dictionary<string, string>(properties.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in properties)
        {
            redacted[key] = IsSecretKey(key) ? Redacted : RedactValue(value);
        }
        return redacted;
    }

    /// <summary>Redacts sensitive values in a single string value.</summary>
    public static string RedactValue(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value ?? string.Empty;
        }

        // Redact common secret patterns embedded in longer strings (e.g. connection strings).
        foreach (var secretKey in SecretKeys)
        {
            if (value.IndexOf(secretKey, StringComparison.OrdinalIgnoreCase) >= 0 &&
                (value.Contains('=') || value.Contains(':') || value.Contains('"')))
            {
                return Redacted;
            }
        }

        return value;
    }

    private static bool IsSecretKey(string key)
    {
        var lower = key.ToLowerInvariant();
        foreach (var secretKey in SecretKeys)
        {
            if (lower.Contains(secretKey))
            {
                return true;
            }
        }
        return false;
    }
}
