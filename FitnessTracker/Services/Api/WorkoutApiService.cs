using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FitnessTracker.Models.Api;

namespace FitnessTracker.Services.Api
{
    /// <summary>
    /// HTTP client for FitnessTracker.Api. The HttpClient it receives already adds the Bearer token to every
    /// request (see <see cref="Auth.AuthHeaderHandler"/>), so this class only deals with workouts.
    /// </summary>
    public sealed class WorkoutApiService(HttpClient http) : IWorkoutApiService
    {
        private const string NetworkMessage = "Cannot reach the server. Is the API running?";

        private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        public async Task<ApiResult<IReadOnlyList<WorkoutDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var result = await SendAsync<List<WorkoutDto>>(HttpMethod.Get, "api/workouts", null, ct);

            return result.IsSuccess
                ? ApiResult<IReadOnlyList<WorkoutDto>>.Success(result.Data ?? [])
                : ApiResult<IReadOnlyList<WorkoutDto>>.From(result);
        }

        public Task<ApiResult<WorkoutDto>> GetAsync(int id, CancellationToken ct = default) =>
            SendAsync<WorkoutDto>(HttpMethod.Get, $"api/workouts/{id}", null, ct);

        public Task<ApiResult<WorkoutDto>> CreateAsync(WorkoutRequestDto workout, CancellationToken ct = default) =>
            SendAsync<WorkoutDto>(HttpMethod.Post, "api/workouts", workout, ct);

        public Task<ApiResult<WorkoutDto>> UpdateAsync(int id, WorkoutRequestDto workout, CancellationToken ct = default) =>
            SendAsync<WorkoutDto>(HttpMethod.Put, $"api/workouts/{id}", workout, ct);

        public async Task<ApiResult> DeleteAsync(int id, CancellationToken ct = default)
        {
            var result = await SendAsync<object>(HttpMethod.Delete, $"api/workouts/{id}", null, ct, expectBody: false);
            return result.IsSuccess ? ApiResult.Success() : result;
        }

        private async Task<ApiResult<T>> SendAsync<T>(
            HttpMethod method,
            string url,
            object? body,
            CancellationToken ct,
            bool expectBody = true)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);

                if (body is not null)
                {
                    request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);
                }

                using var response = await http.SendAsync(request, ct);

                if (!response.IsSuccessStatusCode)
                {
                    return ApiResult<T>.From(await ApiErrorReader.ReadAsync(response));
                }

                if (!expectBody)
                {
                    return new ApiResult<T> { Status = ApiStatus.Ok };
                }

                var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
                return data is null
                    ? ApiResult<T>.Failure(ApiStatus.ServerError, "The server sent an empty answer.")
                    : ApiResult<T>.Success(data);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                // Includes timeouts and a server that is not running.
                return ApiResult<T>.Failure(ApiStatus.NetworkError, NetworkMessage);
            }
        }
    }
}
