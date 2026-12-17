namespace FitnessTracker.Api.Auth;

/// <summary>The "Auth" section. Password is a secret: it comes from User Secrets or an environment variable.</summary>
public sealed class AuthSettings
{
    /// <summary>When false, POST/PUT/DELETE are open (used to test the API without logging in).</summary>
    public bool Enabled { get; set; } = true;

    public string Username { get; set; } = "admin";

    /// <summary>Demo user's password. Never put it in appsettings.json.</summary>
    public string Password { get; set; } = string.Empty;
}
