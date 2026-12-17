using FitnessTracker.Models;
using FitnessTracker.ViewModels;

namespace FitnessTracker.Views;

public partial class DietLogPage : ContentPage
{
    private readonly DietLogViewModel viewModel;

    public DietLogPage(DietLogViewModel viewModel)
    {
        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    // A tap selects the row; toggle its details, then clear the selection so it can be tapped again.
    // (Same pattern as the Workouts list, which avoids an ancestor binding inside the item template.)
    private void OnEntrySelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not FoodEntry entry)
            return;

        EntriesList.SelectedItem = null;
        viewModel.ToggleDetailsCommand.Execute(entry);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }
}
