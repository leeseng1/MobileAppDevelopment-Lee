namespace FitnessTracker.Services.Sync
{
    /// <summary>
    /// Tells the app whether it can reach the server. Wrapped in an interface so the sync logic can be tested
    /// without a device, and so the demo can force "offline" without touching the real network.
    /// </summary>
    public interface INetworkStatus
    {
        /// <summary>True when the device has internet access and offline mode is not being simulated.</summary>
        bool IsOnline { get; }

        /// <summary>Demo switch: when true, <see cref="IsOnline"/> is always false.</summary>
        bool SimulateOffline { get; set; }

        /// <summary>Raised when <see cref="IsOnline"/> may have changed. Can fire on a background thread.</summary>
        event EventHandler? OnlineChanged;
    }
}
