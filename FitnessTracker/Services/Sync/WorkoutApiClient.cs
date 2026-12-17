using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FitnessTracker.Models;

namespace FitnessTracker.Services.Sync
{
    /// <summary>
    /// Talks to FitnessTracker.Api. Translates HTTP results into <see cref="ApiSendResult"/> so the sync logic
    /// only has to decide between "done", "never going to work" and "try again later".
    /// It uses the app's shared HttpClient, whose AuthHeaderHandler adds the login token (Project 4), so this
    /// class never touches the token itself.
    /// </summary>
    public sealed class WorkoutApiClient(HttpClient http) : IWorkoutApiClient
    {
        private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        public async Task<ApiSendResult> CreateWorkoutAsync(WorkoutEntry workout, CancellationToken ct = default)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/workouts")
                {
                    Content = JsonContent.Create(ToRequest(workout), options: JsonOptions)
                };

                using var response = await http.SendAsync(request, ct);

                if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK)
                {
                    var body = await response.Content.ReadFromJsonAsync<WorkoutApiResponse>(JsonOptions, ct);
                    return ApiSendResult.Success(body?.Id ?? 0);
                }

                if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    return ApiSendResult.Rejected("A workout of this type is already logged for that day.");
                }

                if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    return ApiSendResult.Rejected("The server rejected the workout data.");
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
                {
                    // Not the workout's fault: after signing in again the same workout can be sent.
                    return ApiSendResult.Transient("Log in on the Workouts tab, then tap Sync now.");
                }

                return ApiSendResult.Transient($"Server returned {(int)response.StatusCode}.");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                // Includes timeouts (TaskCanceledException without our token being cancelled).
                return ApiSendResult.Transient("Could not reach the server.");
            }
        }

        private static WorkoutApiRequest ToRequest(WorkoutEntry w) => new(
            w.CurrentDate,
            w.ActivityType,
            w.Duration,
            w.Sets,
            w.Reps,
            w.Weight,
            w.IntensityLevel,
            w.CaloriesBurned);

        // Matches FitnessTracker.Api.DTOs.WorkoutRequest (property names are camelCase on the wire).
        private sealed record WorkoutApiRequest(
            DateTime CurrentDate,
            string ActivityType,
            int Duration,
            int Sets,
            int Reps,
            double Weight,
            IntensityLevel IntensityLevel,
            int CaloriesBurned);

        private sealed record WorkoutApiResponse(int Id);
    }
}
