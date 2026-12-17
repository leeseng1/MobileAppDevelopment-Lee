namespace FitnessTracker.Services.Sync
{
    /// <summary>What one sync attempt did.</summary>
    /// <param name="Attempted">Workouts that were sent to the API.</param>
    /// <param name="Synced">Accepted by the API.</param>
    /// <param name="Rejected">Refused by the API (not retried).</param>
    /// <param name="Remaining">Still pending after this attempt.</param>
    /// <param name="WasOffline">Nothing was sent because the device is offline.</param>
    /// <param name="WasAlreadyRunning">Another sync was in progress, so this call did nothing.</param>
    /// <param name="Error">Last temporary error, if the attempt stopped early.</param>
    public sealed record SyncResult(
        int Attempted,
        int Synced,
        int Rejected,
        int Remaining,
        bool WasOffline = false,
        bool WasAlreadyRunning = false,
        string? Error = null)
    {
        public static SyncResult Offline(int pending) => new(0, 0, 0, pending, WasOffline: true);

        public static SyncResult Busy => new(0, 0, 0, 0, WasAlreadyRunning: true);

        /// <summary>True when everything that was waiting is now accepted.</summary>
        public bool AllSynced => !WasOffline && !WasAlreadyRunning && Synced > 0 && Remaining == 0 && Rejected == 0;
    }
}
