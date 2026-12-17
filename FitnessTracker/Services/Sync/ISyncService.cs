namespace FitnessTracker.Services.Sync
{
    public interface ISyncService
    {
        /// <summary>
        /// Pushes every pending workout to the API, oldest first. Stops at the first temporary failure so the
        /// remaining workouts stay pending for the next attempt.
        /// </summary>
        Task<SyncResult> SyncPendingAsync(CancellationToken ct = default);
    }
}
