using FitnessTracker.Services.Interfaces;
using System.ComponentModel;
using FitnessTracker.Models;
using System.Collections.ObjectModel;

namespace FitnessTracker.ViewModels
{
    public class FoodLogViewModel : INotifyPropertyChanged
    {
        private readonly IDataService dataService;

        private readonly INavigationService navigation;

        private string statusMessage = string.Empty;

        public DateTime CurrentDate { get; } = DateTime.Now;

        private string errorMessge = string.Empty;

        private string dailyTotals = string.Empty;

        private DietGoalEntry dietGoal = new();

        public event PropertyChangedEventHandler? PropertyChanged;

        // Today's entries: they drive the totals and progress bars. The full list is on the Diet Log page.
        public ObservableCollection<FoodEntry> FoodEntries { get; set; } = new();

        public IReadOnlyList<MealType> Mealtypes { get; } = Enum.GetValues<MealType>();

        //properties for the input fields
        public string NameInput { get; set; } = string.Empty;

        public string CaloriesInput { get; set; } = string.Empty;

        public string ProteinInput { get; set; } = string.Empty;

        public string CarbsInput { get; set; } = string.Empty;

        public string FatsInput { get; set; } = string.Empty;

        public MealType SelectedMeal { get; set; } = MealType.Breakfast;

        public string ErrorMessage
        {
            get => errorMessge;
            private set
            {
                if (errorMessge == value)
                {
                    return;
                }
                errorMessge = value;
                OnPropertyChanged(nameof(ErrorMessage));
            }
        }

        /// <summary>Confirms a save, since the list is on its own page now.</summary>
        public string StatusMessage
        {
            get => statusMessage;
            private set
            {
                if (statusMessage == value)
                {
                    return;
                }
                statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));
            }
        }

        public string DailyTotals
        {
            get => dailyTotals;
            private set
            {
                if (dailyTotals == value)
                {
                    return;
                }
                dailyTotals = value;
                OnPropertyChanged(nameof(DailyTotals));
            }
        }

        // Properties for displaying progress towards diet goals
        public string CaloriesGoalText =>
            $"Calories: {FoodEntries.Sum(entry => entry.Calories)} / {dietGoal.TargetCalories:0} cal";

        public string ProteinGoalText =>
            $"Protein: {FoodEntries.Sum(entry => entry.Protein):0.#} / {dietGoal.TargetProtein:0.#} g";

        public string CarbsGoalText =>
            $"Carbs: {FoodEntries.Sum(entry => entry.Carbs):0.#} / {dietGoal.TargetCarbs:0.#} g";

        public string FatsGoalText =>
            $"Fats: {FoodEntries.Sum(entry => entry.Fats):0.#} / {dietGoal.TargetFats:0.#} g";

        public double CaloriesProgress =>
            GetProgress(FoodEntries.Sum(entry => entry.Calories), dietGoal.TargetCalories);

        public double ProteinProgress =>
            GetProgress(FoodEntries.Sum(entry => entry.Protein), dietGoal.TargetProtein);

        public double CarbsProgress =>
            GetProgress(FoodEntries.Sum(entry => entry.Carbs), dietGoal.TargetCarbs);

        public double FatsProgress =>
            GetProgress(FoodEntries.Sum(entry => entry.Fats), dietGoal.TargetFats);

        // Commands
        public Command LoadFoodEntriesCommand { get; }

        public Command SaveFoodEntryCommand { get; }

        public Command ViewLogCommand { get; }

        public FoodLogViewModel(IDataService dataService, INavigationService navigation)
        {
            this.dataService = dataService;
            this.navigation = navigation;
            LoadFoodEntriesCommand = new Command(async () => await LoadFoodEntriesAsync());
            SaveFoodEntryCommand = new Command(async () => await SaveFoodEntryAsync());

            ViewLogCommand = new Command(async () => await this.navigation.GoToAsync("diet-log"));

            UpdateDailyTotals();
        }

        // Load food entries for the current date and update daily totals and goal properties
        private async Task LoadFoodEntriesAsync()
        {
            dietGoal = await dataService.GetDietGoalAsync();

            var entries = await dataService.GetFoodEntriesAsync();

            FoodEntries.Clear();

            foreach (var entry in entries
                 .Where(entry => entry.Date.Date == CurrentDate.Date)
                 .OrderByDescending(entry => entry.Date))
            {
                FoodEntries.Add(entry);
            }

            UpdateDailyTotals();
            NotifyGoalProperties();
        }


        // Save a new food entry after validating the input fields, update daily totals and goal properties, and clear the input fields
        private async Task SaveFoodEntryAsync()
        {
            ErrorMessage = string.Empty;
            StatusMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(NameInput))
            {
                ErrorMessage = "Enter a food or drink name.";
                return;
            }

            if (!int.TryParse(CaloriesInput, out var calories) || calories < 0)
            {
                ErrorMessage = "Calories must be zero or greater.";
                return;
            }

            if (!double.TryParse(ProteinInput, out var protein) || protein < 0 ||
                !double.TryParse(CarbsInput, out var carbs) || carbs < 0 ||
                !double.TryParse(FatsInput, out var fats) || fats < 0)
            {
                ErrorMessage = "Protein, carbs, and fats must be zero or greater.";
                return;
            }

            var foodEntry = new FoodEntry
            {
                Date = CurrentDate,
                Meal = SelectedMeal,
                Name = NameInput.Trim(),
                Calories = calories,
                Protein = protein,
                Carbs = carbs,
                Fats = fats
            };

            await dataService.SaveFoodEntryAsync(foodEntry);
            FoodEntries.Insert(0, foodEntry);
            UpdateDailyTotals();
            NotifyGoalProperties();

            StatusMessage = $"Added {foodEntry.Name}.";

            NameInput = string.Empty;
            CaloriesInput = string.Empty;
            ProteinInput = string.Empty;
            CarbsInput = string.Empty;
            FatsInput = string.Empty;

            OnPropertyChanged(nameof(NameInput));
            OnPropertyChanged(nameof(CaloriesInput));
            OnPropertyChanged(nameof(ProteinInput));
            OnPropertyChanged(nameof(CarbsInput));
            OnPropertyChanged(nameof(FatsInput));
        }


        // Update the daily totals string based on the current food entries
        private void UpdateDailyTotals()
        {
            DailyTotals =
                $"Daily Progress — Calories: {FoodEntries.Sum(entry => entry.Calories)}, " +
                $"Protein: {FoodEntries.Sum(entry => entry.Protein):0.#} g, " +
                $"Carbs: {FoodEntries.Sum(entry => entry.Carbs):0.#} g, " +
                $"Fats: {FoodEntries.Sum(entry => entry.Fats):0.#} g";
        }


        // Notify the UI that the goal-related properties have changed, so that progress bars and labels can update
        private void NotifyGoalProperties()
        {
            OnPropertyChanged(nameof(CaloriesGoalText));
            OnPropertyChanged(nameof(ProteinGoalText));
            OnPropertyChanged(nameof(CarbsGoalText));
            OnPropertyChanged(nameof(FatsGoalText));
            OnPropertyChanged(nameof(CaloriesProgress));
            OnPropertyChanged(nameof(ProteinProgress));
            OnPropertyChanged(nameof(CarbsProgress));
            OnPropertyChanged(nameof(FatsProgress));
        }


        // Calculate the progress towards a goal as a value between 0 and 1, clamped to that range
        private static double GetProgress(double current, double target) =>
            target <= 0 ? 0 : Math.Clamp((double)current / target, 0, 1);


        /// Raise the PropertyChanged event for a given property name, if there are any subscribers
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
    
}
