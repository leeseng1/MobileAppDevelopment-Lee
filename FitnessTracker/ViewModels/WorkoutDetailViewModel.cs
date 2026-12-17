using FitnessTracker.Models.Api;
using FitnessTracker.Services.Api;
using FitnessTracker.Services.Auth;
using FitnessTracker.Services.Interfaces;

namespace FitnessTracker.ViewModels
{
    /// <summary>Shows one workout. Edit and Delete need a login.</summary>
    public sealed class WorkoutDetailViewModel : ViewModelBase, IQueryAttributable
    {
        private readonly IWorkoutApiService api;
        private readonly IAuthService auth;
        private readonly INavigationService navigation;

        private int workoutId;
        private WorkoutDto workout = new();
        private string errorMessage = string.Empty;
        private bool isBusy;

        public WorkoutDetailViewModel(IWorkoutApiService api, IAuthService auth, INavigationService navigation)
        {
            this.api = api;
            this.auth = auth;
            this.navigation = navigation;

            EditCommand = new Command(async () => await EditAsync());
            DeleteCommand = new Command(async () => await DeleteAsync());
        }

        public WorkoutDto Workout
        {
            get => workout;
            private set => SetProperty(ref workout, value);
        }

        public string ErrorMessage
        {
            get => errorMessage;
            private set => SetProperty(ref errorMessage, value);
        }

        public bool IsBusy
        {
            get => isBusy;
            private set => SetProperty(ref isBusy, value);
        }

        public Command EditCommand { get; }

        public Command DeleteCommand { get; }

        // Shell passes ?id=... here.
        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("id", out var value) && int.TryParse(Convert.ToString(value), out var id))
            {
                workoutId = id;
            }
        }

        /// <summary>Called when the page appears (also after returning from the edit screen).</summary>
        public async Task LoadAsync()
        {
            if (workoutId == 0)
            {
                return;
            }

            ErrorMessage = string.Empty;
            var result = await api.GetAsync(workoutId);

            if (result.IsSuccess)
            {
                Workout = result.Data!;
            }
            else
            {
                ErrorMessage = result.FullMessage;
            }
        }

        private async Task EditAsync()
        {
            if (!await EnsureLoggedInAsync())
            {
                return;
            }

            await navigation.GoToAsync($"workout-edit?id={workoutId}");
        }

        private async Task DeleteAsync()
        {
            if (IsBusy || !await EnsureLoggedInAsync())
            {
                return;
            }

            var confirmed = await navigation.ConfirmAsync(
                "Delete workout",
                $"Delete \"{Workout.ActivityType}\" from {Workout.DateText}?",
                "Delete",
                "Cancel");

            if (!confirmed)
            {
                return;
            }

            IsBusy = true;

            try
            {
                var result = await api.DeleteAsync(workoutId);

                if (result.IsSuccess || result.Status == ApiStatus.NotFound)
                {
                    await navigation.GoBackAsync();
                    return;
                }

                if (result.Status == ApiStatus.Unauthorized)
                {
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

        private async Task<bool> EnsureLoggedInAsync()
        {
            if (auth.IsLoggedIn)
            {
                return true;
            }

            await navigation.GoToAsync("login");
            return false;
        }
    }
}
