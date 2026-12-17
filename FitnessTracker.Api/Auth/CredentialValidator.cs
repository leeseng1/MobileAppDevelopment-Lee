using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace FitnessTracker.Api.Auth;

/// <summary>
/// Checks the demo user's credentials. Values are hashed first and compared in constant time, so neither the
/// length nor the content of the right answer can be guessed from how long the check takes.
/// </summary>
public sealed class CredentialValidator(IOptions<AuthSettings> options)
{
    public bool IsValid(string? username, string? password)
    {
        var settings = options.Value;

        // Non-short-circuit & so both comparisons always run.
        return FixedTimeEquals(username ?? string.Empty, settings.Username)
             & FixedTimeEquals(password ?? string.Empty, settings.Password);
    }

    private static bool FixedTimeEquals(string provided, string expected) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(provided)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
}
