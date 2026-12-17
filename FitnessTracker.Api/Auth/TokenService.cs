using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FitnessTracker.Api.Auth;

/// <summary>Creates signed JWTs (HS256). The same key, issuer and audience are used to validate them in Program.cs.</summary>
public sealed class TokenService(IOptions<JwtSettings> options) : ITokenService
{
    public TokenResult CreateToken(string username)
    {
        var settings = options.Value;
        var expires = DateTime.UtcNow.AddMinutes(settings.ExpiresMinutes);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));

        var descriptor = new SecurityTokenDescriptor
        {
            // "sub" identifies the user; "name" is what User.Identity.Name reads (see NameClaimType in Program.cs).
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", username),
                new Claim("name", username)
            ]),
            Expires = expires,
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return new TokenResult(token, expires);
    }
}
