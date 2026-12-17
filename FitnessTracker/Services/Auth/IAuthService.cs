using FitnessTracker.Services.Api;

namespace FitnessTracker.Services.Auth
{
    public interface IAuthService
    {
        /// <summary>True when a token that has not expired is stored.</summary>
        bool IsLoggedIn { get; }

        /// <summary>Name of the logged-in user, or null.</summary>
        string? Username { get; }

        /// <summary>Loads a token saved by an earlier session (safe to call more than once).</summary>
        Task InitializeAsync();

        Task<ApiResult> LoginAsync(string username, string password);

        Task LogoutAsync();
    }
}
