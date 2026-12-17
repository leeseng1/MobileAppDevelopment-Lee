using System.Globalization;
using FitnessTracker.Models;
using FitnessTracker.Models.Api;
using FitnessTracker.Services.Api;
using FitnessTracker.Services.Auth;
using FitnessTracker.Services.Interfaces;

namespace FitnessTracker.ViewModels
{
    /// <summary>Create (no id) or edit (id) a workout. Every save goes through the API.</summary>
    public sealed class WorkoutEditViewModel : ViewModelBase, IQueryAttributable
    {
        private readonly IWorkoutApiService api;
        private readonly IAuthService auth;
        private readonly INavigationService navigation;

        private int? workoutId;
        private bool loaded;

        private string activityType = string.Empty;
        private DateTime workoutDate = DateTime.Today;
        private string duration = string.Empty;
        private string calories = string.Empty;
        private string sets = "0";
        private string reps = "0";
        private string weight = "0";
        private IntensityLevel selectedIntensity = IntensityLevel.Medium;
        private string errorMessage = string.Empty;
        private bool isBusy;

        public WorkoutEditViewModel(IWorkoutApiService api, IAuthService auth, INavigationService navigation)
        {
            this.api = api;
            this.auth = auth;
            this.navigation = navigation;

            SaveCommand = new Command(async () => await SaveAsync());
            CancelCommand = new Command(async () => await navigation.GoBackAsync());
        }

        public string PageTitle => workoutId is null ? "New workout" : "Edit workout";

        public IReadOnlyList<IntensityLevel> IntensityLevels { get; } = Enum.GetValues<IntensityLevel>();

        public string ActivityType
        {
            get => activityType;
            set => SetProperty(ref activityType, value);
        }

        public DateTime WorkoutDate
        {
            get => workoutDate;
            set => SetProperty(ref workoutDate, value);
        }

        public string Duration
        {
            get => duration;
            set => SetProperty(ref duration, value);
        }

        public string Calories
        {
            get => calories;
            set => SetProperty(ref calories, value);
        }

        public string Sets
        {
            get => sets;
            set => SetProperty(ref sets, value);
        }

        public string Reps
        {
            get => reps;
            set => SetProperty(ref reps, value);
        }

        public string Weight
        {
            get => weight;
            set => SetProperty(ref weight, value);
        }

        public IntensityLevel SelectedIntensity
        {
            get => selectedIntensity;
            set => SetProperty(ref selectedIntensity, value);
        }

        public string ErrorMessage
        {
            get => errorMessage;
            private set => SetProperty(ref errorMessage, value);
        }

        public bool IsBusy
        {
            get => isBusy;
            private set
            {
                if (SetProperty(ref isBusy, value))
                {
                    OnPropertyChanged(nameof(IsNotBusy));
                }
            }
        }

        public bool IsNotBusy => !IsBusy;

        public Command SaveCommand { get; }

        public Command CancelCommand { get; }

        // Shell passes ?id=... when editing; nothing when creating.
        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("id", out var value) && int.TryParse(Convert.ToString(value), out var id))
            {
                workoutId = id;
                OnPropertyChanged(nameof(PageTitle));
            }
        }

        /// <summary>Called when the page appears. In edit mode, fills the form with the saved workout once.</summary>
        public async Task LoadAsync()
        {
            if (workoutId is null || loaded)
            {
                return;
            }

            var result = await api.GetAsync(workoutId.Value);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.FullMessage;
                return;
            }

            var saved = result.Data!;
            ActivityType = saved.ActivityType;
            WorkoutDate = saved.CurrentDate.Date;
            Duration = saved.Duration.ToString(CultureInfo.InvariantCulture);
            Calories = saved.CaloriesBurned.ToString(CultureInfo.InvariantCulture);
            Sets = saved.Sets.ToString(CultureInfo.InvariantCulture);
            Reps = saved.Reps.ToString(CultureInfo.InvariantCulture);
            Weight = saved.Weight.ToString(CultureInfo.InvariantCulture);
            SelectedIntensity = saved.IntensityLevel;
            loaded = true;
        }

        private async Task SaveAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;

            // Only checks that numbers are numbers. Ranges (duration 1-1440 and so on) are enforced by the API,
            // and its messages are shown here exactly as it sends them.
            if (!TryBuildRequest(out var request, out var problems))
            {
                ErrorMessage = string.Join(Environment.NewLine, problems);
                return;
            }

            IsBusy = true;

            try
            {
                var result = workoutId is null
                    ? await api.CreateAsync(request)
                    : await api.UpdateAsync(workoutId.Value, request);

                if (result.IsSuccess)
                {
                    await navigation.GoBackAsync();
                    return;
                }

                if (result.Status == ApiStatus.Unauthorized)
                {
                    // Token missing or expired: send the user to log in; the form stays filled in behind it.
                    ErrorMessage = "Your session has ended. Please log in and save again.";
                    await navigation.GoToAsync("login");
                    return;
                }

                ErrorMessage = result.FullMessage;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool TryBuildRequest(out WorkoutRequestDto request, out List<string> problems)
        {
            problems = new List<string>();
            request = new WorkoutRequestDto();

            if (!TryWholeNumber(Duration, "Duration", required: true, out var minutes, problems) |
                !TryWholeNumber(Calories, "Calories", required: true, out var kcal, problems) |
                !TryWholeNumber(Sets, "Sets", required: false, out var setCount, problems) |
                !TryWholeNumber(Reps, "Reps", required: false, out var repCount, problems))
            {
                return false;
            }

            var weightValue = 0.0;
            if (!string.IsNullOrWhiteSpace(Weight) &&
                (!double.TryParse(Weight, NumberStyles.Float, CultureInfo.InvariantCulture, out weightValue) ||
                 !double.IsFinite(weightValue)))
            {
                problems.Add("Weight must be a number.");
                return false;
            }

            request = new WorkoutRequestDto
            {
                CurrentDate = WorkoutDate.Date,
                ActivityType = ActivityType?.Trim() ?? string.Empty,
                Duration = minutes,
                Sets = setCount,
                Reps = repCount,
                Weight = weightValue,
                IntensityLevel = SelectedIntensity,
                CaloriesBurned = kcal
            };

            return true;
        }

        private static bool TryWholeNumber(string? text, string label, bool required, out int value, List<string> problems)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
            {
                if (!required)
                {
                    return true;
                }

                problems.Add($"{label} is required.");
                return false;
            }

            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                problems.Add($"{label} must be a whole number.");
                return false;
            }

            return true;
        }
    }
}
