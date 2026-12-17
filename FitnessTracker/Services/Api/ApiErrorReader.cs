using System.Net;
using System.Text.Json;

namespace FitnessTracker.Services.Api
{
    /// <summary>Turns a failed HTTP response into an <see cref="ApiResult"/> with a readable message.</summary>
    public static class ApiErrorReader
    {
        public static async Task<ApiResult> ReadAsync(HttpResponseMessage response)
        {
            var body = response.Content is null ? string.Empty : await response.Content.ReadAsStringAsync();
            var errors = ExtractErrors(body);
            var detail = ExtractText(body, "detail") ?? ExtractText(body, "title");

            return response.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    ApiResult.Failure(ApiStatus.Unauthorized, "Please log in to continue."),

                HttpStatusCode.BadRequest =>
                    ApiResult.Failure(ApiStatus.ValidationFailed, "Some values are not valid.", errors),

                HttpStatusCode.NotFound =>
                    ApiResult.Failure(ApiStatus.NotFound, "That workout no longer exists."),

                HttpStatusCode.Conflict =>
                    ApiResult.Failure(ApiStatus.Conflict, detail ?? "That workout conflicts with an existing one."),

                _ => ApiResult.Failure(ApiStatus.ServerError, "The server had a problem. Please try again.")
            };
        }

        /// <summary>
        /// ASP.NET validation errors look like { "errors": { "duration": ["Duration must be ..."] } }.
        /// Returns every message, in order.
        /// </summary>
        public static IReadOnlyList<string> ExtractErrors(string body)
        {
            var messages = new List<string>();

            if (string.IsNullOrWhiteSpace(body))
            {
                return messages;
            }

            try
            {
                using var document = JsonDocument.Parse(body);

                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("errors", out var errors) &&
                    errors.ValueKind == JsonValueKind.Object)
                {
                    foreach (var field in errors.EnumerateObject())
                    {
                        if (field.Value.ValueKind == JsonValueKind.Array)
                        {
                            messages.AddRange(field.Value.EnumerateArray()
                                .Where(item => item.ValueKind == JsonValueKind.String)
                                .Select(item => item.GetString()!));
                        }
                        else if (field.Value.ValueKind == JsonValueKind.String)
                        {
                            messages.Add(field.Value.GetString()!);
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Not JSON: no field errors to show.
            }

            return messages;
        }

        private static string? ExtractText(string body, string property)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(body);

                return document.RootElement.ValueKind == JsonValueKind.Object &&
                       document.RootElement.TryGetProperty(property, out var value) &&
                       value.ValueKind == JsonValueKind.String
                    ? value.GetString()
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
