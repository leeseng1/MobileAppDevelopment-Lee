using FitnessTracker.Services.Sync;

namespace FitnessTracker.Services
{
    /// <summary>
    /// Wraps MAUI's Connectivity API. <see cref="SimulateOffline"/> lets the demo (and manual testing) behave
    /// as if the network were down without switching Wi-Fi off.
    /// </summary>
    public sealed class MauiNetworkStatus : INetworkStatus
    {
        private bool simulateOffline;

        public MauiNetworkStatus()
        {
            Connectivity.Current.ConnectivityChanged += (_, _) => OnlineChanged?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? OnlineChanged;

        public bool IsOnline =>
            !simulateOffline && Connectivity.Current.NetworkAccess == NetworkAccess.Internet;

        public bool SimulateOffline
        {
            get => simulateOffline;
            set
            {
                if (simulateOffline == value)
                {
                    return;
                }

                simulateOffline = value;
                OnlineChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
