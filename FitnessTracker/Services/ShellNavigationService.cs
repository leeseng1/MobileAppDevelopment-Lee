using FitnessTracker.Services.Interfaces;

namespace FitnessTracker.Services
{
    public sealed class ShellNavigationService : INavigationService
    {
        public Task GoToAsync(string route) => Shell.Current.GoToAsync(route);

        public Task GoBackAsync() => Shell.Current.GoToAsync("..");

        public Task ShowMessageAsync(string title, string message) =>
            Shell.Current.DisplayAlert(title, message, "OK");

        public Task<bool> ConfirmAsync(string title, string message, string accept = "Yes", string cancel = "No") =>
            Shell.Current.DisplayAlert(title, message, accept, cancel);
    }
}
