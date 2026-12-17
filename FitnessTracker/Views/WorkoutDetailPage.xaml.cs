using FitnessTracker.ViewModels;

namespace FitnessTracker.Views;

public partial class WorkoutDetailPage : ContentPage
{
    private readonly WorkoutDetailViewModel viewModel;

    public WorkoutDetailPage(WorkoutDetailViewModel viewModel)
    {
        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    // Reloads each time so changes made on the edit screen show up when coming back.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }
}
