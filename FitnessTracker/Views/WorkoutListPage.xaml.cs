using FitnessTracker.ViewModels;

namespace FitnessTracker.Views;

public partial class WorkoutListPage : ContentPage
{
    private readonly WorkoutListViewModel viewModel;

    public WorkoutListPage(WorkoutListViewModel viewModel)
    {
        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    // A tap selects the row; open it, then clear the selection so it can be tapped again.
    private void OnWorkoutSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Models.WorkoutListItem workout)
            return;

        WorkoutsList.SelectedItem = null;
        viewModel.OpenCommand.Execute(workout);
    }

    // Runs on first display and again after coming back from login, add, edit or delete.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }
}
