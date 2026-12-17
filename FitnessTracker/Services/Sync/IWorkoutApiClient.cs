using FitnessTracker.Models;

namespace FitnessTracker.Services.Sync
{
    public interface IWorkoutApiClient
    {
        /// <summary>Sends one workout to POST /api/workouts. Never throws for network or HTTP problems.</summary>
        Task<ApiSendResult> CreateWorkoutAsync(WorkoutEntry workout, CancellationToken ct = default);
    }
}
