using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FitnessTracker.Api.Tests;

/// <summary>
/// Starts the real API in memory with authentication ON and the Json data source.
/// Settings are passed as environment variables because Program.cs reads them before the app is built;
/// environment variables also override User Secrets, so these tests never depend on your local secrets.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "integration-test-password";

    public ApiFactory()
    {
        Environment.SetEnvironmentVariable("DataSource", "Json");
        Environment.SetEnvironmentVariable("Auth__Enabled", "true");
        Environment.SetEnvironmentVariable("Auth__Username", "admin");
        Environment.SetEnvironmentVariable("Auth__Password", Password);
        Environment.SetEnvironmentVariable("Jwt__Key", "integration-tests-only-signing-key-0123456789");
    }
}

/// <summary>The Project 4 auth rules, checked end to end over HTTP: reads are public, writes need a valid JWT.</summary>
public class AuthRulesTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    // A far-future date so test workouts never collide with real ones (same activity + same day = 409).
    private static object NewWorkout(int duration = 30) => new
    {
        currentDate = new DateTime(2041, 1, 1).AddDays(Random.Shared.Next(0, 3000)),
        activityType = "IntegrationTest",
        duration,
        intensityLevel = "Medium",
        caloriesBurned = 120
    };

    private async Task<string> LoginAsync()
    {
        var response = await client.PostAsJsonAsync("api/auth/login", new { username = "admin", password = ApiFactory.Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("token").GetString()!;
    }

    private static HttpRequestMessage WithToken(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    [Fact]
    public async Task Reading_workouts_needs_no_login()
    {
        var response = await client.GetAsync("api/workouts");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_refused()
    {
        var response = await client.PostAsJsonAsync("api/auth/login", new { username = "admin", password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Creating_without_a_token_is_refused()
    {
        var response = await client.PostAsJsonAsync("api/workouts", NewWorkout());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Creating_with_a_forged_token_is_refused()
    {
        var response = await client.SendAsync(WithToken(HttpMethod.Post, "api/workouts", "not.a.real-token", NewWorkout()));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Deleting_without_a_token_is_refused()
    {
        var response = await client.DeleteAsync("api/workouts/999999");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_data_is_rejected_with_the_field_name()
    {
        var token = await LoginAsync();

        var response = await client.SendAsync(WithToken(HttpMethod.Post, "api/workouts", token, NewWorkout(duration: 0)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("duration", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Logged_in_user_can_create_update_and_delete()
    {
        var token = await LoginAsync();

        var created = await client.SendAsync(WithToken(HttpMethod.Post, "api/workouts", token, NewWorkout()));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var id = body.RootElement.GetProperty("id").GetInt32();

        try
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"api/workouts/{id}")).StatusCode);

            var updated = await client.SendAsync(WithToken(HttpMethod.Put, $"api/workouts/{id}", token, NewWorkout(duration: 45)));
            Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

            var deleted = await client.SendAsync(WithToken(HttpMethod.Delete, $"api/workouts/{id}", token));
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"api/workouts/{id}")).StatusCode);
        }
        finally
        {
            // Leave the JSON file as we found it even if an assertion failed.
            await client.SendAsync(WithToken(HttpMethod.Delete, $"api/workouts/{id}", token));
        }
    }
}
