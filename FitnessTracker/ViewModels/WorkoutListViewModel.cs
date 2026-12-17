using System.Collections.ObjectModel;
using FitnessTracker.Models;
using FitnessTracker.Services.Api;
using FitnessTracker.Services.Auth;
using FitnessTracker.Services.Interfaces;
using FitnessTracker.Services.Sync;

namespace FitnessTracker.ViewModels
{
    /// <summary>
    /// Every workout in one list: the API's workouts plus the ones saved on this phone (Quick Log) that have
    /// not reached the server yet. Browsing is public; adding, editing and deleting need a login.
    /// </summary>
    public sealed class WorkoutListViewModel : ViewModelBase
    {
        private readonly IWorkoutApiService api;
        private readonly IWorkoutLocalStore phoneStore;
        private readonly IAuthService auth;
        private readonly INavigationService navigation;

        private bool isBusy;
        private string errorMessage = string.Empty;
        private string authStatus = string.Empty;
        private string authButtonText = "Log in";

        public WorkoutListViewModel(
            IWorkoutApiService api,
            IWorkoutLocalStore phoneStore,
            IAuthService auth,
            INavigationService navigation)
        {
            this.api = api;
            this.phoneStore = phoneStore;
            this.auth = auth;
            this.navigation = navigation;

            LoadCommand = new Command(async () => await LoadAsync());
            AddCommand = new Command(async () => await AddAsync());
            OpenCommand = new Command<WorkoutListItem>(async workout => await OpenAsync(workout));
            AuthCommand = new Command(async () => await ToggleLoginAsync());
        }

        public ObservableCollection<WorkoutListItem> Workouts { get; } = new();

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

        public Command<WorkoutListItem> OpenCommand { get; }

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

                var phone = await LoadPhoneWorkoutsAsync();
                var result = await api.GetAllAsync();

                IReadOnlyList<WorkoutListItem> rows;
                if (result.IsSuccess)
                {
                    rows = WorkoutListMerger.Merge(result.Data!, phone);
                }
                else
                {
                    // No server: still show what is saved on the phone.
                    ErrorMessage = phone.Count > 0
                        ? $"{result.FullMessage} Showing workouts saved on this device."
                        : result.FullMessage;
                    rows = WorkoutListMerger.PhoneOnly(phone);
                }

                Workouts.Clear();
                foreach (var row in rows)
                {
                    Workouts.Add(row);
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

        private async Task<IReadOnlyList<WorkoutEntry>> LoadPhoneWorkoutsAsync()
        {
            try
            {
                return await phoneStore.GetAllAsync();
            }
            catch (Exception)
            {
                // The phone log is extra information here; the API list still works without it.
                return [];
            }
        }

        private async Task OpenAsync(WorkoutListItem? workout)
        {
            if (workout is null)
            {
                return;
            }

            if (workout.ServerId is not int id)
            {
                // Edit and delete go through the API, so a workout that has not been synced cannot be opened yet.
                await navigation.ShowMessageAsync(
                    workout.ActivityType,
                    workout.IsRejected
                        ? $"{workout.SyncLabel}. This workout stays on this device only."
                        : "This workout is saved on this device and will sync when you are online and logged in. You can open it once it reaches the server.");
                return;
            }

            await navigation.GoToAsync($"workout-detail?id={id}");
        }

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
