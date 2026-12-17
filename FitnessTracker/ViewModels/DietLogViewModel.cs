using System.Collections.ObjectModel;
using FitnessTracker.Models;
using FitnessTracker.Services.Interfaces;

namespace FitnessTracker.ViewModels
{
    /// <summary>The dedicated diet log page: every food entry, newest first. Opened from the Diet tab.</summary>
    public sealed class DietLogViewModel : ViewModelBase
    {
        private readonly IDataService dataService;

        private bool isBusy;
        private string errorMessage = string.Empty;
        private string summary = string.Empty;

        public DietLogViewModel(IDataService dataService)
        {
            this.dataService = dataService;

            LoadCommand = new Command(async () => await LoadAsync());
            ToggleDetailsCommand = new Command<FoodEntry>(entry =>
            {
                if (entry is not null)
                {
                    entry.IsDetailsExpanded = !entry.IsDetailsExpanded;
                }
            });
        }

        public ObservableCollection<FoodEntry> FoodEntries { get; } = new();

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

        /// <summary>Short line above the list, e.g. "12 entries, 3 today".</summary>
        public string Summary
        {
            get => summary;
            private set => SetProperty(ref summary, value);
        }

        public Command LoadCommand { get; }

        /// <summary>Tap an entry to show or hide its calories and macros.</summary>
        public Command<FoodEntry> ToggleDetailsCommand { get; }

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
                var entries = await dataService.GetFoodEntriesAsync();

                FoodEntries.Clear();
                foreach (var entry in entries.OrderByDescending(entry => entry.Date))
                {
                    FoodEntries.Add(entry);
                }

                var today = FoodEntries.Count(entry => entry.Date.Date == DateTime.Today);
                Summary = $"{FoodEntries.Count} entries, {today} today. Tap an entry for details.";
            }
            catch (Exception)
            {
                ErrorMessage = "Could not load the diet log. Pull down to try again.";
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
