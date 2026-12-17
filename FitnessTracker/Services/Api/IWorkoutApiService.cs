using FitnessTracker.Models.Api;

namespace FitnessTracker.Services.Api
{
    /// <summary>Every workout the app shows or saves goes through here (the app never touches a database).</summary>
    public interface IWorkoutApiService
    {
        Task<ApiResult<IReadOnlyList<WorkoutDto>>> GetAllAsync(CancellationToken ct = default);

        Task<ApiResult<WorkoutDto>> GetAsync(int id, CancellationToken ct = default);

        Task<ApiResult<WorkoutDto>> CreateAsync(WorkoutRequestDto workout, CancellationToken ct = default);

        Task<ApiResult<WorkoutDto>> UpdateAsync(int id, WorkoutRequestDto workout, CancellationToken ct = default);

        Task<ApiResult> DeleteAsync(int id, CancellationToken ct = default);
    }
}
