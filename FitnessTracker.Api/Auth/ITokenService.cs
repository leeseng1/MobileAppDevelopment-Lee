namespace FitnessTracker.Api.Auth;

public sealed record TokenResult(string Token, DateTime ExpiresAtUtc);

// interface for creating JWT tokens. Implemented by TokenService.
public interface ITokenService
{
    TokenResult CreateToken(string username);
}
