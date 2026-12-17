namespace FitnessTracker.Models
{
    /// <summary>
    /// Where a locally saved workout stands with the server.
    /// </summary>
    public enum SyncStatus
    {
        /// <summary>Saved on the device, not yet accepted by the API (will be retried).</summary>
        Pending,

        /// <summary>The API accepted the workout.</summary>
        Synced,

        /// <summary>The API refused the workout (validation or duplicate). It is not retried.</summary>
        Rejected
    }
}
