using FitnessTracker.Api.Auth;
using FitnessTracker.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitnessTracker.Api.Controllers;

/// <summary>Issues JWTs. The only endpoint that accepts a password.</summary>
[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly CredentialValidator _credentials;
    private readonly ITokenService _tokens;
    private readonly ILogger<AuthController> _logger;

    public AuthController(CredentialValidator credentials, ITokenService tokens, ILogger<AuthController> logger)
    {
        _credentials = credentials;
        _tokens = tokens;
        _logger = logger;
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Login(LoginRequest request)
    {
        if (!_credentials.IsValid(request.Username, request.Password))
        {
            // The password is never logged, only who tried.
            _logger.LogWarning("Failed login attempt for user {Username}", request.Username);

            return Problem(
                title: "Invalid username or password.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = _tokens.CreateToken(request.Username);
        _logger.LogInformation("User {Username} logged in; token expires at {ExpiresAtUtc:u}", request.Username, result.ExpiresAtUtc);

        return Ok(new LoginResponse
        {
            Token = result.Token,
            ExpiresAtUtc = result.ExpiresAtUtc,
            Username = request.Username
        });
    }
}
