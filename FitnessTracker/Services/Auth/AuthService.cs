using System.Net.Http.Json;
using System.Text.Json;
using FitnessTracker.Models.Api;
using FitnessTracker.Services.Api;

namespace FitnessTracker.Services.Auth
{
    /// <summary>Logs in against POST /api/auth/login and keeps the token in the <see cref="ITokenStore"/>.</summary>
    public sealed class AuthService(HttpClient http, ITokenStore tokens) : IAuthService
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private StoredToken? current;
        private bool initialized;

        public bool IsLoggedIn => current is not null && !current.IsExpired(DateTime.UtcNow);

        public string? Username => IsLoggedIn ? current!.Username : null;

        public async Task InitializeAsync()
        {
            if (initialized)
            {
                return;
            }

            current = await tokens.GetAsync();
            initialized = true;
        }

        public async Task<ApiResult> LoginAsync(string username, string password)
        {
            // A stale token must not ride along with a login request.
            await tokens.ClearAsync();
            current = null;
            initialized = true;

            try
            {
                var request = new LoginRequestDto { Username = username.Trim(), Password = password };
                using var response = await http.PostAsJsonAsync("api/auth/login", request, JsonOptions);

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return ApiResult.Failure(ApiStatus.Unauthorized, "Invalid username or password.");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var failure = await ApiErrorReader.ReadAsync(response);
                    return ApiResult.Failure(failure.Status, failure.Message, failure.Errors);
                }

                var login = await response.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions);
                if (login is null || string.IsNullOrWhiteSpace(login.Token))
                {
                    return ApiResult.Failure(ApiStatus.ServerError, "The server did not send a login token.");
                }

                current = new StoredToken(login.Token, login.ExpiresAtUtc, login.Username);
                await tokens.SaveAsync(current);

                return ApiResult.Success();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                return ApiResult.Failure(ApiStatus.NetworkError, "Cannot reach the server. Is the API running?");
            }
        }

        public async Task LogoutAsync()
        {
            current = null;
            await tokens.ClearAsync();
        }
    }
}
