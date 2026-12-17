using FitnessTracker.ViewModels;

namespace FitnessTracker.Views;

public partial class WorkoutEditPage : ContentPage
{
    private readonly WorkoutEditViewModel viewModel;

    public WorkoutEditPage(WorkoutEditViewModel viewModel)
    {
        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    // In edit mode this fills the form from the saved workout (once).
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }
}
