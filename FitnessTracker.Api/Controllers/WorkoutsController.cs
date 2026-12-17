using FitnessTracker.Api.Auth;
using FitnessTracker.Api.DTOs;
using FitnessTracker.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitnessTracker.Api.Controllers;


/// <summary>
/// Provides endpoints for managing workouts.
/// </summary>
/// <remarks>Supports listing, retrieving, creating, updating, and deleting workouts.</remarks>
[ApiController]
[Route("api/workouts")]
public class WorkoutsController : ControllerBase
{
    private readonly IWorkoutService _service;
    private readonly ILogger<WorkoutsController> _logger;

    public WorkoutsController(IWorkoutService service, ILogger<WorkoutsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WorkoutResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? type, CancellationToken ct)
    {
        var workouts = await _service.GetAllAsync(type, ct);
        return Ok(workouts);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var workout = await _service.GetByIdAsync(id, ct);
        return workout is null ? NotFound() : Ok(workout);
    }

    [HttpPost]
    [Authorize(Policy = AuthPolicies.Write)]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(WorkoutRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);

        switch (result.Outcome)
        {
            case WorkoutOutcome.Success:
                _logger.LogInformation(
                    "Workout {WorkoutId} ({ActivityType}) created by {User}",
                    result.Workout!.Id, result.Workout.ActivityType, CurrentUser());
                return CreatedAtAction(nameof(GetById), new { id = result.Workout.Id }, result.Workout);

            case WorkoutOutcome.Duplicate:
                _logger.LogWarning("Create refused: duplicate {ActivityType} workout", request.ActivityType);
                return DuplicateProblem();

            default:
                throw new InvalidOperationException($"Unexpected outcome: {result.Outcome}");
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthPolicies.Write)]
    [ProducesResponseType(typeof(WorkoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, WorkoutRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);

        switch (result.Outcome)
        {
            case WorkoutOutcome.Success:
                _logger.LogInformation("Workout {WorkoutId} updated by {User}", id, CurrentUser());
                return Ok(result.Workout);

            case WorkoutOutcome.NotFound:
                _logger.LogWarning("Update refused: workout {WorkoutId} not found", id);
                return NotFound();

            case WorkoutOutcome.Duplicate:
                _logger.LogWarning("Update refused: workout {WorkoutId} would duplicate another workout", id);
                return DuplicateProblem();

            default:
                throw new InvalidOperationException($"Unexpected outcome: {result.Outcome}");
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthPolicies.Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var outcome = await _service.DeleteAsync(id, ct);

        if (outcome == WorkoutOutcome.Success)
        {
            _logger.LogInformation("Workout {WorkoutId} deleted by {User}", id, CurrentUser());
            return NoContent();
        }

        _logger.LogWarning("Delete refused: workout {WorkoutId} not found", id);
        return NotFound();
    }

    // "anonymous" when authentication is switched off.
    private string CurrentUser() => User.Identity?.Name ?? "anonymous";

    private ObjectResult DuplicateProblem() => Problem(
        title: "Duplicate workout",
        detail: "A workout of this activity type is already logged for that day.",
        statusCode: StatusCodes.Status409Conflict);
}