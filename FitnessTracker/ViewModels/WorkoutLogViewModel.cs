using FitnessTracker.Models;
using FitnessTracker.Services;
using FitnessTracker.Services.Interfaces;
using FitnessTracker.Services.Sync;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Windows.Input;

namespace FitnessTracker.ViewModels
{
    public class WorkoutLogViewModel : INotifyPropertyChanged
    {
        // Keeps the sync spinner on screen long enough to be noticed when the API answers instantly.
        private static readonly TimeSpan MinSyncDisplay = TimeSpan.FromMilliseconds(900);

        private readonly IWorkoutLocalStore workoutStore;

        private readonly ISyncService syncService;

        private readonly INetworkStatus network;

        private readonly IPhotoService photoService;

        private readonly IWorkoutGoalStore workoutGoalStore;

        public DateTime CurrentDate { get; } = DateTime.Now;

        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<WorkoutEntry> WorkoutEntries { get; set; } = new();

        public ObservableCollection<WorkoutGoalCardViewModel> WorkoutGoals { get; } = new();

        public IReadOnlyList<IntensityLevel> IntensityLevels { get;  } = Enum.GetValues<IntensityLevel>();  

        public IReadOnlyList<Frequency> Frequencies { get; } = Enum.GetValues<Frequency>();

        public string ActivityTypeInput { get; set; } = string.Empty;

        public string DurationInput { get; set; } = string.Empty;

        public string CaloriesInput { get; set; } = string.Empty;

        public IntensityLevel SelectedIntensity { get; set; } = IntensityLevel.Medium;

        private bool isRecurring;
        public bool IsRecurring { 
            get => isRecurring;
            set
            {
                if (isRecurring == value)
                {
                    return;
                }
                isRecurring = value;
                OnPropertyChanged(nameof(IsRecurring));
            }
        }

        public Frequency SelectedFrequency { get; set; } = Frequency.Weekly;

        private bool hasReminder;
        public bool HasReminder
        {
            get => hasReminder;
            set
            {
                if (hasReminder == value)
                {
                    return;
                }
                hasReminder = value;
                OnPropertyChanged(nameof(HasReminder));
            }
        }

        public DateTime ReminderDate { get; set; } = DateTime.Today.AddDays(1);

        public TimeSpan ReminderTime { get; set; } = new(9, 0, 0);

        private string errorMessage = string.Empty;
        public string ErrorMessage
        {
            get => errorMessage;

            private set
            {
                if (errorMessage == value)
                {
                    return;
                }

                errorMessage = value;
                OnPropertyChanged(nameof(ErrorMessage));
            }
        }

        // ---- Photo (device hardware feature) ----

        private string? pendingPhotoPath;
        /// <summary>The photo chosen for the workout that is being recorded (not saved yet).</summary>
        public string? PendingPhotoPath
        {
            get => pendingPhotoPath;
            private set
            {
                if (pendingPhotoPath == value)
                {
                    return;
                }

                pendingPhotoPath = value;
                OnPropertyChanged(nameof(PendingPhotoPath));
                OnPropertyChanged(nameof(HasPendingPhoto));
            }
        }

        public bool HasPendingPhoto => !string.IsNullOrEmpty(PendingPhotoPath);

        public bool CanTakePhoto => photoService.CanTakePhoto;

        private string photoMessage = string.Empty;
        public string PhotoMessage
        {
            get => photoMessage;
            private set
            {
                if (photoMessage == value)
                {
                    return;
                }

                photoMessage = value;
                OnPropertyChanged(nameof(PhotoMessage));
            }
        }

        // ---- Offline save and sync ----

        private bool isSyncing;
        /// <summary>True while workouts are being sent to the API (drives the sync animation).</summary>
        public bool IsSyncing
        {
            get => isSyncing;
            private set
            {
                if (isSyncing == value)
                {
                    return;
                }

                isSyncing = value;
                OnPropertyChanged(nameof(IsSyncing));
            }
        }

        /// <summary>True when the last sync sent everything that was waiting (drives the check-mark animation).</summary>
        public bool LastSyncSucceeded { get; private set; }

        private string syncStatusText = string.Empty;
        public string SyncStatusText
        {
            get => syncStatusText;
            private set
            {
                if (syncStatusText == value)
                {
                    return;
                }

                syncStatusText = value;
                OnPropertyChanged(nameof(SyncStatusText));
            }
        }

        private int pendingCount;
        public int PendingCount
        {
            get => pendingCount;
            private set
            {
                if (pendingCount == value)
                {
                    return;
                }

                pendingCount = value;
                OnPropertyChanged(nameof(PendingCount));
            }
        }

        /// <summary>Demo switch that makes the app behave as if the network were down.</summary>
        public bool IsOfflineMode
        {
            get => network.SimulateOffline;
            set
            {
                if (network.SimulateOffline == value)
                {
                    return;
                }

                network.SimulateOffline = value;
                OnPropertyChanged(nameof(IsOfflineMode));
                OnPropertyChanged(nameof(ConnectionText));
            }
        }

        public string ConnectionText => network.IsOnline ? "Online" : "Offline";

        // Commands
        public Command LoadWorkoutsCommand { get; }

        public Command<double> SaveWorkoutCommand { get; }

        public Command TakePhotoCommand { get; }

        public Command ChoosePhotoCommand { get; }

        public Command RemovePhotoCommand { get; }

        public Command SyncNowCommand { get; }

        public WorkoutLogViewModel(
            IWorkoutLocalStore workoutStore,
            ISyncService syncService,
            INetworkStatus network,
            IPhotoService photoService,
            IWorkoutGoalStore workoutGoalStore)
        {
            this.workoutStore = workoutStore;
            this.syncService = syncService;
            this.network = network;
            this.photoService = photoService;
            this.workoutGoalStore = workoutGoalStore;

            LoadWorkoutsCommand = new Command(async () => await LoadWorkoutsAsync());

            // SaveWorkoutCommand is executed when the user swipes the thumb far enough to trigger a save action.
            SaveWorkoutCommand = new Command<double>(async progress =>
            {
                if (progress >= 0.88)
                {
                    await SaveWorkoutAsync();
                }
            });

            TakePhotoCommand = new Command(async () => await AttachPhotoAsync(photoService.TakePhotoAsync));
            ChoosePhotoCommand = new Command(async () => await AttachPhotoAsync(photoService.PickPhotoAsync));
            RemovePhotoCommand = new Command(RemovePendingPhoto);
            SyncNowCommand = new Command(async () => await SyncAsync(manual: true));
        }

        /// <summary>Called when the page appears: start reacting to connectivity changes.</summary>
        public void Activate()
        {
            network.OnlineChanged -= OnNetworkChanged;
            network.OnlineChanged += OnNetworkChanged;
            OnPropertyChanged(nameof(ConnectionText));
        }

        /// <summary>Called when the page disappears.</summary>
        public void Deactivate()
        {
            network.OnlineChanged -= OnNetworkChanged;
        }

        private void OnNetworkChanged(object? sender, EventArgs e)
        {
            // Connectivity events can arrive on a background thread; UI-bound state must change on the UI thread.
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                OnPropertyChanged(nameof(ConnectionText));

                if (network.IsOnline)
                {
                    await SyncAsync(manual: false);
                }
                else
                {
                    UpdateCounts();
                    SyncStatusText = PendingCount > 0
                        ? $"Offline. {PendingCount} workout(s) will sync when you are back online."
                        : "Offline. New workouts are saved on this device.";
                }
            });
        }

        // Load workouts (from the on-device database) and goals
        private async Task LoadWorkoutsAsync()
        {
            await RefreshEntriesAsync();

            var goals = await workoutGoalStore.GetWorkoutGoalsAsync();

            WorkoutGoals.Clear();
            foreach (var goal in goals)
            {
                WorkoutGoals.Add(new WorkoutGoalCardViewModel(goal, SaveGoalProgressAsync));
            }

            // Anything saved while offline (or left over from the last session) is sent now if we can.
            if (PendingCount > 0 && network.IsOnline)
            {
                await SyncAsync(manual: false);
            }
        }

        private async Task RefreshEntriesAsync()
        {
            var workouts = await workoutStore.GetAllAsync();

            WorkoutEntries.Clear();
            foreach (var workout in workouts)
            {
                WorkoutEntries.Add(workout);
            }

            UpdateCounts();
        }

        private void UpdateCounts()
        {
            PendingCount = WorkoutEntries.Count(workout => workout.IsPending);
            OnPropertyChanged(nameof(ConnectionText));
        }

        // Save a new workout entry on the device after validating the input fields, then sync if we are online.
        private async Task SaveWorkoutAsync()
        {
            ErrorMessage = string.Empty;

            var reminderDateTime = ReminderDate.Date + ReminderTime;

            var input = WorkoutInputValidator.Validate(
                ActivityTypeInput,
                DurationInput,
                CaloriesInput,
                HasReminder,
                reminderDateTime,
                DateTime.Now);

            if (!input.IsValid)
            {
                ErrorMessage = input.Error!;
                return;
            }

            var workout = new WorkoutEntry
            {
                ActivityType = input.Activity,
                CurrentDate = DateTime.Now,
                Duration = input.Duration,
                IntensityLevel = SelectedIntensity,
                CaloriesBurned = input.Calories,
                IsRecurring = IsRecurring,
                Frequency = SelectedFrequency,
                HasReminder = HasReminder,
                ReminderDateTime = reminderDateTime,
                PhotoPath = PendingPhotoPath
            };

            try
            {
                // Always saved locally first, so nothing is lost when there is no connection.
                await workoutStore.AddAsync(workout);
            }
            catch (Exception)
            {
                ErrorMessage = "Could not save the workout on this device. Please try again.";
                return;
            }

            WorkoutEntries.Insert(0, workout);
            UpdateCounts();

            ActivityTypeInput = string.Empty;
            DurationInput = string.Empty;
            CaloriesInput = string.Empty;
            IsRecurring = false;
            PendingPhotoPath = null;
            PhotoMessage = string.Empty;

            OnPropertyChanged(nameof(ActivityTypeInput));
            OnPropertyChanged(nameof(DurationInput));
            OnPropertyChanged(nameof(CaloriesInput));
            OnPropertyChanged(nameof(IsRecurring));

            if (network.IsOnline)
            {
                await SyncAsync(manual: false);
            }
            else
            {
                SyncStatusText = $"Saved offline. {PendingCount} workout(s) will sync when you are back online.";
            }
        }

        // Push pending workouts to the API and refresh the list. Safe to call from several triggers at once.
        private async Task SyncAsync(bool manual)
        {
            if (IsSyncing)
            {
                return;
            }

            UpdateCounts();

            if (!network.IsOnline)
            {
                SyncStatusText = PendingCount > 0
                    ? $"Offline. {PendingCount} workout(s) will sync when you are back online."
                    : "Offline. New workouts are saved on this device.";
                return;
            }

            if (PendingCount == 0)
            {
                if (manual)
                {
                    SyncStatusText = "Everything is already synced.";
                }

                return;
            }

            LastSyncSucceeded = false;
            SyncStatusText = $"Syncing {PendingCount} workout(s)...";
            IsSyncing = true;

            try
            {
                var started = DateTime.UtcNow;
                SyncResult? result = null;

                try
                {
                    result = await syncService.SyncPendingAsync();
                }
                catch (Exception)
                {
                    SyncStatusText = "Sync failed unexpectedly. It will try again later.";
                }

                var elapsed = DateTime.UtcNow - started;
                if (elapsed < MinSyncDisplay)
                {
                    await Task.Delay(MinSyncDisplay - elapsed);
                }

                await RefreshEntriesAsync();

                if (result is not null)
                {
                    LastSyncSucceeded = result.AllSynced;
                    SyncStatusText = Describe(result);
                }
            }
            finally
            {
                IsSyncing = false;
            }
        }

        /// Describe the result of a sync attempt in a user-friendly way.
        private static string Describe(SyncResult result)
        {
            if (result.WasOffline)
            {
                return $"Offline. {result.Remaining} workout(s) waiting to sync.";
            }

            if (result.Error is not null)
            {
                return $"Could not finish syncing: {result.Error} {result.Remaining} workout(s) will be retried.";
            }

            if (result.Rejected > 0)
            {
                return $"{result.Synced} synced, {result.Rejected} not accepted by the server (see the list).";
            }

            return $"All caught up. {result.Synced} workout(s) synced.";
        }

        // Ask the camera or photo library for a picture to attach to the workout being recorded.
        private async Task AttachPhotoAsync(Func<Task<PhotoResult>> getPhoto)
        {
            PhotoMessage = string.Empty;

            var result = await getPhoto();

            if (result.Succeeded)
            {
                // Replacing a picture that was never saved: remove the old copy so files do not pile up.
                DeletePendingPhotoFile();
                PendingPhotoPath = result.Path;
            }
            else if (!result.Cancelled)
            {
                PhotoMessage = result.Error ?? "Could not add the photo.";
            }
        }

        private void RemovePendingPhoto()
        {
            DeletePendingPhotoFile();
            PendingPhotoPath = null;
            PhotoMessage = string.Empty;
        }

        private void DeletePendingPhotoFile()
        {
            if (string.IsNullOrEmpty(PendingPhotoPath))
            {
                return;
            }

            try
            {
                File.Delete(PendingPhotoPath);
            }
            catch (Exception)
            {
                // Best effort: a leftover file in the app's own folder is harmless.
            }
        }

        // Save the progress for a specific workout goal after validating the input value
        private async Task SaveGoalProgressAsync(WorkoutGoalCardViewModel card)
        {
            card.ErrorMessage = string.Empty;

            if (!double.TryParse(card.ProgressInput, out var newValue) ||
                !double.IsFinite(newValue) ||
                newValue < 0)
            {
                card.ErrorMessage = $"Enter a valid non-negative value in {card.Goal.Unit}.";
                return;
            }

            // Save a separate candidate first so the displayed goal stays unchanged
            // if SQLite reports a failure.
            var updatedGoal = new WorkoutGoalEntry
            {
                Id = card.Goal.Id,
                Title = card.Goal.Title,
                Type = card.Goal.Type,
                Unit = card.Goal.Unit,
                StartingValue = card.Goal.StartingValue,
                TargetValue = card.Goal.TargetValue,
                CurrentValue = newValue,
                StartDate = card.Goal.StartDate,
                EndDate = card.Goal.EndDate
            };

            try
            {
                await workoutGoalStore.UpdateWorkoutGoalAsync(updatedGoal);
            }
            catch (Exception)
            {
                card.ErrorMessage = "Could not save progress. Please try again.";
                return;
            }

            // Update the displayed goal only after the database save succeeds.
            card.Goal.CurrentValue = newValue;
            card.ProgressInput = string.Empty;
        }

        // Notify property changed for a given property name
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
