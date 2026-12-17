namespace FitnessTracker.Services.Interfaces
{
    /// <summary>Lets view models navigate and show messages without knowing about Shell or pages.</summary>
    public interface INavigationService
    {
        Task GoToAsync(string route);

        Task GoBackAsync();

        Task ShowMessageAsync(string title, string message);

        Task<bool> ConfirmAsync(string title, string message, string accept = "Yes", string cancel = "No");
    }
}
