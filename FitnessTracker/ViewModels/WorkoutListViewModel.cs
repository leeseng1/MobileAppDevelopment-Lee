using System.Collections.ObjectModel;
using FitnessTracker.Models.Api;
using FitnessTracker.Services.Api;
using FitnessTracker.Services.Auth;
using FitnessTracker.Services.Interfaces;

namespace FitnessTracker.ViewModels
{
    /// <summary>Browse workouts (public). Adding, editing and deleting need a login.</summary>
    public sealed class WorkoutListViewModel : ViewModelBase
    {
        private readonly IWorkoutApiService api;
        private readonly IAuthService auth;
        private readonly INavigationService navigation;

        private bool isBusy;
        private string errorMessage = string.Empty;
        private string authStatus = string.Empty;
        private string authButtonText = "Log in";

        public WorkoutListViewModel(IWorkoutApiService api, IAuthService auth, INavigationService navigation)
        {
            this.api = api;
            this.auth = auth;
            this.navigation = navigation;

            LoadCommand = new Command(async () => await LoadAsync());
            AddCommand = new Command(async () => await AddAsync());
            OpenCommand = new Command<WorkoutDto>(async workout => await OpenAsync(workout));
            AuthCommand = new Command(async () => await ToggleLoginAsync());
        }

        public ObservableCollection<WorkoutDto> Workouts { get; } = new();

        public bool IsBusy
        {
            get => isBusy;
            private set => SetProperty(ref isBusy, value);
        }

        public string ErrorMessage
        {
            get => errorMessage;
            private set => SetProperty(ref errorMessage, value);
        }

        public string AuthStatus
        {
            get => authStatus;
            private set => SetProperty(ref authStatus, value);
        }

        public string AuthButtonText
        {
            get => authButtonText;
            private set => SetProperty(ref authButtonText, value);
        }

        public Command LoadCommand { get; }

        public Command AddCommand { get; }

        public Command<WorkoutDto> OpenCommand { get; }

        public Command AuthCommand { get; }

        /// <summary>Called when the page appears (also after coming back from login, edit or delete).</summary>
        public async Task LoadAsync()
        {
            if (IsBusy)
            {
                return;
            }

            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                await auth.InitializeAsync();
                RefreshAuthState();

                var result = await api.GetAllAsync();

                if (!result.IsSuccess)
                {
                    ErrorMessage = result.FullMessage;
                    return;
                }

                Workouts.Clear();
                foreach (var workout in result.Data!.OrderByDescending(w => w.CurrentDate).ThenByDescending(w => w.Id))
                {
                    Workouts.Add(workout);
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task AddAsync()
        {
            // Browsing is open to everyone; writing needs a login.
            if (!auth.IsLoggedIn)
            {
                await navigation.GoToAsync("login");
                return;
            }

            await navigation.GoToAsync("workout-edit");
        }

        private Task OpenAsync(WorkoutDto? workout) =>
            workout is null ? Task.CompletedTask : navigation.GoToAsync($"workout-detail?id={workout.Id}");

        private async Task ToggleLoginAsync()
        {
            if (auth.IsLoggedIn)
            {
                await auth.LogoutAsync();
                RefreshAuthState();
                return;
            }

            await navigation.GoToAsync("login");
        }

        private void RefreshAuthState()
        {
            if (auth.IsLoggedIn)
            {
                AuthStatus = $"Signed in as {auth.Username}";
                AuthButtonText = "Log out";
            }
            else
            {
                AuthStatus = "Browsing as a guest. Log in to add, edit or delete.";
                AuthButtonText = "Log in";
            }
        }
    }
}
