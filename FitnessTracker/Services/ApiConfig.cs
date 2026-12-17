namespace FitnessTracker.Services
{
    /// <summary>Where the app finds FitnessTracker.Api while developing.</summary>
    public static class ApiConfig
    {
        // Run the API with:  dotnet run --project FitnessTracker.Api --launch-profile http   (listens on port 5272)
        private const int Port = 5272;

        /// <summary>
        /// The Android emulator reaches the PC through 10.0.2.2; every other target uses localhost.
        /// </summary>
        public static string BaseUrl =>
            DeviceInfo.Platform == DevicePlatform.Android
                ? $"http://10.0.2.2:{Port}/"
                : $"http://localhost:{Port}/";
    }
}
