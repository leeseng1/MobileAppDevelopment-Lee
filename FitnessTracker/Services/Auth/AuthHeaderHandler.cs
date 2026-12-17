using System.Net;
using System.Net.Http.Headers;

namespace FitnessTracker.Services.Auth
{
    /// <summary>
    /// Adds "Authorization: Bearer &lt;token&gt;" to every request when a valid token is stored. If the API answers
    /// 401 to a request that carried a token, the token is no longer good, so it is removed (the user must log in again).
    /// </summary>
    public sealed class AuthHeaderHandler(ITokenStore tokens) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var stored = await tokens.GetAsync();
            var sentToken = false;

            if (stored is not null && !stored.IsExpired(DateTime.UtcNow) && request.Headers.Authorization is null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", stored.Token);
                sentToken = true;
            }

            var response = await base.SendAsync(request, cancellationToken);

            if (sentToken && response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await tokens.ClearAsync();
            }

            return response;
        }
    }
}
