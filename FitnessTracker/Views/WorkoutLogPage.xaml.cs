using FitnessTracker.ViewModels;
using System.ComponentModel;
using System.Security.Cryptography.X509Certificates;

namespace FitnessTracker.Views;

public partial class WorkoutLogPage : ContentPage
{
	private readonly WorkoutLogViewModel viewModel;

    private double panStartX;

    // True while the sync arrow should keep turning.
    private bool isSpinning;

    public WorkoutLogPage(WorkoutLogViewModel viewModel)
	{
		InitializeComponent();

        this.viewModel = viewModel;

        BindingContext = viewModel;

        viewModel.PropertyChanged += OnViewModelPropertyChanged;
	}

    protected override void OnAppearing()
    {
        base.OnAppearing();

        viewModel.Activate();
        viewModel.LoadWorkoutsCommand.Execute(null);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        viewModel.Deactivate();
    }

    // Starts or finishes the sync animation when the view model says syncing began or ended.
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(WorkoutLogViewModel.IsSyncing))
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (viewModel.IsSyncing)
            {
                await SpinSyncIconAsync();
            }
            else
            {
                await ShowSyncFinishedAsync();
            }
        });
    }

    // The arrow rotates continuously until syncing ends.
    private async Task SpinSyncIconAsync()
    {
        if (isSpinning)
        {
            return;
        }

        isSpinning = true;

        Microsoft.Maui.Controls.ViewExtensions.CancelAnimations(SyncDoneIcon);
        SyncDoneIcon.Opacity = 0;
        SyncDoneIcon.Scale = 0;
        SyncIcon.Opacity = 1;

        while (isSpinning) 
        {
            await SyncIcon.RotateToAsync(360, 700, Easing.Linear);
            SyncIcon.Rotation = 0;
        }
    }

    // Stops the spinner. If everything synced, the arrow fades out and a green check mark pops in, then fades away.
    private async Task ShowSyncFinishedAsync()
    {
        isSpinning = false;
        Microsoft.Maui.Controls.ViewExtensions.CancelAnimations(SyncIcon);
        SyncIcon.Rotation = 0;

        if (!viewModel.LastSyncSucceeded)
        {
            SyncIcon.Opacity = 1;
            return;
        }

        await SyncIcon.FadeToAsync(0, 120);

        SyncDoneIcon.Opacity = 1;
        await SyncDoneIcon.ScaleToAsync(1.4, 180, Easing.CubicOut);
        await SyncDoneIcon.ScaleToAsync(1.0, 140, Easing.CubicIn);

        await Task.Delay(1200);

        await SyncDoneIcon.FadeToAsync(0, 250);
        SyncDoneIcon.Scale = 0;

        await SyncIcon.FadeToAsync(1, 150);
    }

    // Handle the pan gesture for the swipe-to-save functionality, 
    // updating the position of the thumb and the progress fill based on the user's swipe.
    private async void OnSwipePanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        switch (e.StatusType)
        {

            case GestureStatus.Started:
                panStartX = SwipeThumb.TranslationX;
                break;

            case GestureStatus.Running:
            {
                var maxX = Math.Max(0, SwipeTrack.Width - SwipeThumb.Width - SwipeThumb.Margin.Left - SwipeThumb.Margin.Right);

                var x = Math.Clamp(panStartX + e.TotalX, 0, maxX);

                var progress = maxX == 0 ? 0 : x / maxX;

                SwipeThumb.TranslationX = x;

                ProgressFill.WidthRequest = Math.Min(SwipeTrack.Width - 8, x + SwipeThumb.Width);

                ProgressFill.Opacity = progress;

                break;
            }

            // When the gesture is completed or canceled, check if the swipe was sufficient to trigger the save action.
            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                {
                    var maxX = Math.Max(0, SwipeTrack.Width - SwipeThumb.Width - SwipeThumb.Margin.Left - SwipeThumb.Margin.Right);

                    // If the swipe was completed and the thumb was dragged far enough, execute the save command with the calculated progress.
                    if (e.StatusType == GestureStatus.Completed && maxX > 0 && SwipeThumb.TranslationX / maxX >= 0.88)
                    {
                        var progress = Math.Clamp(SwipeThumb.TranslationX / maxX, 0, 1);
                        viewModel.SaveWorkoutCommand.Execute(progress);
                    }

                    await SwipeThumb.TranslateToAsync(0, 0, 220, Easing.CubicOut);
                    ProgressFill.WidthRequest = 0;
                    ProgressFill.Opacity = 0;

                    break;
                }
        }
    }
}