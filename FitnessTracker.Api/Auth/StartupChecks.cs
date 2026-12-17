namespace FitnessTracker.Api.Auth;

public static class StartupChecks
{
    private const string Help =
        "Set it with User Secrets, for example: dotnet user-secrets set \"{0}\" \"<value>\" --project FitnessTracker.Api (see README).";

    /// <summary>Fails fast with a clear message if a required secret is missing. Never prints the secret itself.</summary>
    public static void RequireSecrets(AuthSettings auth, JwtSettings jwt)
    {
        if (jwt.Key.Length < JwtSettings.MinimumKeyLength)
        {
            throw new InvalidOperationException(
                $"Jwt:Key is missing or shorter than {JwtSettings.MinimumKeyLength} characters. " + string.Format(Help, "Jwt:Key"));
        }

        if (string.IsNullOrWhiteSpace(auth.Password))
        {
            throw new InvalidOperationException("Auth:Password is not set. " + string.Format(Help, "Auth:Password"));
        }
    }
}
