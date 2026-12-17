namespace FitnessTracker.Services
{
    /// <summary>The outcome of validating the "Record a workout" form.</summary>
    public sealed record WorkoutInput(string? Error, string Activity = "", int Duration = 0, int Calories = 0)
    {
        public bool IsValid => Error is null;
    }

    /// <summary>
    /// Form validation. The limits match the API's WorkoutRequest rules, so a workout that passes here will not be
    /// refused by the server later (which would leave it stuck as "Rejected" after syncing).
    /// </summary>
    public static class WorkoutInputValidator
    {
        public const int MinActivityLength = 2;
        public const int MaxActivityLength = 50;
        public const int MinDuration = 1;
        public const int MaxDuration = 1440;
        public const int MinCalories = 0;
        public const int MaxCalories = 20000;

        public static WorkoutInput Validate(
            string? activity,
            string? duration,
            string? calories,
            bool hasReminder,
            DateTime reminderDateTime,
            DateTime now)
        {
            var trimmed = activity?.Trim() ?? string.Empty;

            if (trimmed.Length == 0)
            {
                return new WorkoutInput("Enter an activity type.");
            }

            if (trimmed.Length < MinActivityLength || trimmed.Length > MaxActivityLength)
            {
                return new WorkoutInput($"Activity type must be between {MinActivityLength} and {MaxActivityLength} characters.");
            }

            if (!int.TryParse(duration, out var minutes) || minutes < MinDuration || minutes > MaxDuration)
            {
                return new WorkoutInput($"Duration must be a whole number between {MinDuration} and {MaxDuration} minutes.");
            }

            if (!int.TryParse(calories, out var kcal) || kcal < MinCalories || kcal > MaxCalories)
            {
                return new WorkoutInput($"Calories must be a whole number between {MinCalories} and {MaxCalories}.");
            }

            if (hasReminder && reminderDateTime <= now)
            {
                return new WorkoutInput("Reminder date and time must be in the future.");
            }

            return new WorkoutInput(null, trimmed, minutes, kcal);
        }
    }
}
