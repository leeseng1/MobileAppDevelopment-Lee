namespace FitnessTracker.Services
{
    /// <summary>Where the app finds FitnessTracker.Api while developing.</summary>
    public static class ApiConfig
    {
        // Run the API with:  dotnet run --project FitnessTracker.Api --launch-profile http   (listens on port 5272)
        private const int Port = 5272;

        /// <summary>
        /// The Android emulator reaches the PC through 10.0.2.2. A real phone (and every other target) uses
        /// localhost; on a USB-connected phone, forward it to the PC with:  adb reverse tcp:5272 tcp:5272
        /// </summary>
        public static string BaseUrl =>
            DeviceInfo.Platform == DevicePlatform.Android && DeviceInfo.DeviceType == DeviceType.Virtual
                ? $"http://10.0.2.2:{Port}/"
                : $"http://localhost:{Port}/";
    }
}
