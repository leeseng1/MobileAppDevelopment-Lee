using System.Net;
using System.Text;
using FitnessTracker.Models;
using FitnessTracker.Models.Api;
using FitnessTracker.Services.Api;
using FitnessTracker.Services.Auth;
using Xunit;

namespace FitnessTracker.Tests;

/// <summary>
/// The Project 4 client code the final project keeps: login, the token header, and the workout API service.
/// The network is replaced by a recording handler; everything else is the real app code.
/// </summary>
public class ApiClientAndAuthTests
{
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; } =
            _ => new HttpResponseMessage(HttpStatusCode.NotFound);

        public List<(string Method, string Path, string? Auth, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method.Method, request.RequestUri!.AbsolutePath, request.Headers.Authorization?.ToString(), body));
            return Respond(request);
        }
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("connection refused");
    }

    private readonly MemoryTokenStore tokens = new();
    private readonly RecordingHandler network = new();
    private readonly HttpClient http;

    public ApiClientAndAuthTests()
    {
        // Same pipeline as MauiProgram: AuthHeaderHandler in front of the network.
        http = new HttpClient(new AuthHeaderHandler(tokens) { InnerHandler = network })
        {
            BaseAddress = new Uri("http://localhost:5272/")
        };
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string json) =>
        new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static string LoginJson(string token, int minutes = 30) =>
        $"{{\"token\":\"{token}\",\"expiresAtUtc\":\"{DateTime.UtcNow.AddMinutes(minutes):o}\",\"username\":\"admin\"}}";

    private Task LogInAsync(string token = "abc.def.ghi") =>
        tokens.SaveAsync(new StoredToken(token, DateTime.UtcNow.AddMinutes(30), "admin"));

    [Fact]
    public async Task Browsing_is_public_so_no_header_is_sent_when_logged_out()
    {
        network.Respond = _ => Json(HttpStatusCode.OK,
            "[{\"id\":2,\"currentDate\":\"2026-12-17T07:00:00\",\"activityType\":\"Run\",\"duration\":30,\"intensityLevel\":\"High\",\"caloriesBurned\":300}]");

        var result = await new WorkoutApiService(http).GetAllAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(IntensityLevel.High, result.Data![0].IntensityLevel);
        Assert.Null(network.Requests[^1].Auth);
    }

    [Fact]
    public async Task Successful_login_stores_the_token()
    {
        network.Respond = _ => Json(HttpStatusCode.OK, LoginJson("abc.def.ghi"));
        var auth = new AuthService(http, tokens);

        var result = await auth.LoginAsync("admin", "pw");

        Assert.True(result.IsSuccess);
        Assert.True(auth.IsLoggedIn);
        Assert.Equal("abc.def.ghi", tokens.Current!.Token);
        Assert.Contains("\"username\":\"admin\"", network.Requests[^1].Body);
    }

    [Fact]
    public async Task Wrong_password_is_reported_and_nothing_is_stored()
    {
        network.Respond = _ => Json(HttpStatusCode.Unauthorized, "{\"title\":\"Invalid username or password.\"}");
        var auth = new AuthService(http, tokens);

        var result = await auth.LoginAsync("admin", "nope");

        Assert.Equal(ApiStatus.Unauthorized, result.Status);
        Assert.False(auth.IsLoggedIn);
        Assert.Null(tokens.Current);
    }

    [Fact]
    public async Task Writes_carry_the_bearer_token_after_login()
    {
        await LogInAsync();
        network.Respond = _ => Json(HttpStatusCode.Created,
            "{\"id\":9,\"activityType\":\"Run\",\"duration\":30,\"currentDate\":\"2026-12-17T00:00:00\",\"intensityLevel\":\"Medium\"}");

        var result = await new WorkoutApiService(http).CreateAsync(new WorkoutRequestDto
        {
            ActivityType = "Run",
            Duration = 30,
            CurrentDate = new DateTime(2026, 12, 17),
            IntensityLevel = IntensityLevel.Medium
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(9, result.Data!.Id);
        Assert.Equal("Bearer abc.def.ghi", network.Requests[^1].Auth);
        Assert.Contains("\"intensityLevel\":\"Medium\"", network.Requests[^1].Body);
    }

    [Fact]
    public async Task Expired_token_is_not_sent()
    {
        await tokens.SaveAsync(new StoredToken("old", DateTime.UtcNow.AddMinutes(-1), "admin"));
        network.Respond = _ => Json(HttpStatusCode.OK, "[]");

        await new WorkoutApiService(http).GetAllAsync();

        Assert.Null(network.Requests[^1].Auth);
    }

    [Fact]
    public async Task A_401_after_sending_a_token_logs_the_user_out()
    {
        await LogInAsync();
        network.Respond = _ => new HttpResponseMessage(HttpStatusCode.Unauthorized);

        var result = await new WorkoutApiService(http).DeleteAsync(9);

        Assert.Equal(ApiStatus.Unauthorized, result.Status);
        Assert.Null(tokens.Current);
    }

    [Fact]
    public async Task Validation_errors_from_the_api_are_readable()
    {
        await LogInAsync();
        network.Respond = _ => Json(HttpStatusCode.BadRequest,
            "{\"title\":\"One or more validation errors occurred.\",\"errors\":{\"duration\":[\"Duration must be between 1 and 1440 minutes.\"]}}");

        var result = await new WorkoutApiService(http).CreateAsync(new WorkoutRequestDto());

        Assert.Equal(ApiStatus.ValidationFailed, result.Status);
        Assert.Contains("1440", result.FullMessage);
    }

    [Fact]
    public async Task Duplicate_is_reported_as_a_conflict()
    {
        await LogInAsync();
        network.Respond = _ => Json(HttpStatusCode.Conflict,
            "{\"title\":\"Duplicate workout\",\"detail\":\"A workout of this activity type is already logged for that day.\"}");

        var result = await new WorkoutApiService(http).CreateAsync(new WorkoutRequestDto());

        Assert.Equal(ApiStatus.Conflict, result.Status);
        Assert.Contains("already logged", result.Message);
    }

    [Fact]
    public async Task Server_down_becomes_a_network_error_not_a_crash()
    {
        var dead = new HttpClient(new FailingHandler()) { BaseAddress = new Uri("http://localhost:1/") };

        var result = await new WorkoutApiService(dead).GetAllAsync();

        Assert.Equal(ApiStatus.NetworkError, result.Status);
    }
}
