using FitnessTracker.Models;

namespace FitnessTracker.Services.Sync
{
    /// <summary>The on-device (SQLite) copy of the workout log. This is the source of truth for the UI.</summary>
    public interface IWorkoutLocalStore
    {
        /// <summary>All workouts, newest first.</summary>
        Task<IReadOnlyList<WorkoutEntry>> GetAllAsync();

        /// <summary>Workouts still waiting for the server, oldest first.</summary>
        Task<IReadOnlyList<WorkoutEntry>> GetPendingAsync();

        Task AddAsync(WorkoutEntry workout);

        Task MarkSyncedAsync(int id, int serverId);

        Task MarkRejectedAsync(int id, string error);
    }
}
