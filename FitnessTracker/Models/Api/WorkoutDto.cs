namespace FitnessTracker.Models.Api
{
    /// <summary>A workout as the API returns it (GET, and the body of POST/PUT responses).</summary>
    public class WorkoutDto
    {
        public int Id { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime CurrentDate { get; set; }

        public string ActivityType { get; set; } = string.Empty;

        public int Duration { get; set; }

        public int Sets { get; set; }

        public int Reps { get; set; }

        public double Weight { get; set; }

        public IntensityLevel IntensityLevel { get; set; }

        public int CaloriesBurned { get; set; }

        // Display helpers for the list and detail screens.
        public string DateText => CurrentDate.ToString("MMM d, yyyy");

        public string Summary => $"{DateText}  |  {Duration} min  |  {IntensityLevel}  |  {CaloriesBurned} kcal";
    }

    /// <summary>The body sent to POST /api/workouts and PUT /api/workouts/{id}.</summary>
    public class WorkoutRequestDto
    {
        public DateTime CurrentDate { get; set; }

        public string ActivityType { get; set; } = string.Empty;

        public int Duration { get; set; }

        public int Sets { get; set; }

        public int Reps { get; set; }

        public double Weight { get; set; }

        public IntensityLevel IntensityLevel { get; set; }

        public int CaloriesBurned { get; set; }
    }

    /// <summary>The body sent to POST /api/auth/login.</summary>
    public class LoginRequestDto
    {
        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }

    /// <summary>The body returned by POST /api/auth/login.</summary>
    public class LoginResponseDto
    {
        public string Token { get; set; } = string.Empty;

        public DateTime ExpiresAtUtc { get; set; }

        public string Username { get; set; } = string.Empty;
    }
}
