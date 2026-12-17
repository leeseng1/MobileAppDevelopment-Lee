using System.Net;
using System.Text;
using FitnessTracker.Models;
using FitnessTracker.Services.Auth;
using FitnessTracker.Services.Sync;
using Xunit;

namespace FitnessTracker.Tests;

public class WorkoutApiClientTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return await respond(request);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string body) =>
        new(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static (WorkoutApiClient client, StubHandler handler) Create(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> respond, string? token = null)
    {
        // Same pipeline as the app: AuthHeaderHandler in front of the (stubbed) network.
        var handler = new StubHandler(respond);
        var tokens = new MemoryTokenStore();
        if (token is not null)
        {
            tokens.SaveAsync(new StoredToken(token, DateTime.UtcNow.AddHours(1), "admin")).Wait();
        }

        var http = new HttpClient(new AuthHeaderHandler(tokens) { InnerHandler = handler })
        {
            BaseAddress = new Uri("http://localhost:5272/")
        };
        return (new WorkoutApiClient(http), handler);
    }

    private static WorkoutEntry Sample() => new()
    {
        Id = 1,
        ActivityType = "Running",
        Duration = 30,
        CaloriesBurned = 300,
        IntensityLevel = IntensityLevel.High,
        CurrentDate = new DateTime(2026, 12, 16, 8, 0, 0)
    };

    [Fact]
    public async Task Created_response_is_a_success_with_the_server_id()
    {
        var (client, handler) = Create(_ => Task.FromResult(Json(HttpStatusCode.Created, "{\"id\":42,\"activityType\":\"Running\"}")));

        var result = await client.CreateWorkoutAsync(Sample());

        Assert.Equal(ApiSendOutcome.Success, result.Outcome);
        Assert.Equal(42, result.ServerId);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("/api/workouts", handler.LastRequest.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task Request_body_uses_the_api_field_names_and_string_enums()
    {
        var (client, handler) = Create(_ => Task.FromResult(Json(HttpStatusCode.Created, "{\"id\":1}")));

        await client.CreateWorkoutAsync(Sample());

        Assert.Contains("\"activityType\":\"Running\"", handler.LastBody);
        Assert.Contains("\"duration\":30", handler.LastBody);
        Assert.Contains("\"caloriesBurned\":300", handler.LastBody);
        Assert.Contains("\"intensityLevel\":\"High\"", handler.LastBody);
    }

    [Fact]
    public async Task Conflict_is_rejected_because_retrying_cannot_help()
    {
        var (client, _) = Create(_ => Task.FromResult(Json(HttpStatusCode.Conflict, "{}")));

        var result = await client.CreateWorkoutAsync(Sample());

        Assert.Equal(ApiSendOutcome.Rejected, result.Outcome);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Bad_request_is_rejected()
    {
        var (client, _) = Create(_ => Task.FromResult(Json(HttpStatusCode.BadRequest, "{}")));

        var result = await client.CreateWorkoutAsync(Sample());

        Assert.Equal(ApiSendOutcome.Rejected, result.Outcome);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(401)]
    [InlineData(403)]
    public async Task Server_errors_and_auth_problems_are_temporary(int status)
    {
        var (client, _) = Create(_ => Task.FromResult(Json((HttpStatusCode)status, "{}")));

        var result = await client.CreateWorkoutAsync(Sample());

        Assert.Equal(ApiSendOutcome.Transient, result.Outcome);
    }

    [Fact]
    public async Task Network_failure_is_temporary_not_an_exception()
    {
        var (client, _) = Create(_ => throw new HttpRequestException("connection refused"));

        var result = await client.CreateWorkoutAsync(Sample());

        Assert.Equal(ApiSendOutcome.Transient, result.Outcome);
    }

    [Fact]
    public async Task Timeout_is_temporary()
    {
        var (client, _) = Create(_ => throw new TaskCanceledException("timed out"));

        var result = await client.CreateWorkoutAsync(Sample());

        Assert.Equal(ApiSendOutcome.Transient, result.Outcome);
    }

    [Fact]
    public async Task Cancelling_the_sync_is_not_swallowed()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var (client, _) = Create(_ => throw new OperationCanceledException(cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.CreateWorkoutAsync(Sample(), cts.Token));
    }

    [Fact]
    public async Task Sync_sends_the_login_token_through_the_shared_handler()
    {
        var (client, handler) = Create(_ => Task.FromResult(Json(HttpStatusCode.Created, "{\"id\":1}")), token: "abc123");

        await client.CreateWorkoutAsync(Sample());

        Assert.Equal("Bearer", handler.LastRequest!.Headers.Authorization!.Scheme);
        Assert.Equal("abc123", handler.LastRequest.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task Sync_sends_no_authorization_header_when_logged_out()
    {
        var (client, handler) = Create(_ => Task.FromResult(Json(HttpStatusCode.Created, "{\"id\":1}")));

        await client.CreateWorkoutAsync(Sample());

        Assert.Null(handler.LastRequest!.Headers.Authorization);
    }
}
