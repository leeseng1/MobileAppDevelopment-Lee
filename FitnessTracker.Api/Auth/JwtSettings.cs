namespace FitnessTracker.Api.Auth;

/// <summary>The "Jwt" section. Key is a secret: it comes from User Secrets or an environment variable.</summary>
public sealed class JwtSettings
{
    public const int MinimumKeyLength = 32;

    /// <summary>Signing key (at least 32 characters). Never put it in appsettings.json.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Issuer (who created the token).</summary>
    public string Issuer { get; set; } = "FitnessTracker.Api";

    /// <summary>Audience (who the token is for).</summary>
    public string Audience { get; set; } = "FitnessTracker.App";

    /// <summary>Expiration time in minutes.</summary>
    public int ExpiresMinutes { get; set; } = 60;
}
