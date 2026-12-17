using FitnessTracker.Services.Auth;
using FitnessTracker.Services.Interfaces;

namespace FitnessTracker.ViewModels
{
    public sealed class LoginViewModel : ViewModelBase
    {
        private readonly IAuthService auth;
        private readonly INavigationService navigation;

        private string username = "admin";
        private string password = string.Empty;
        private string errorMessage = string.Empty;
        private bool isBusy;

        public LoginViewModel(IAuthService auth, INavigationService navigation)
        {
            this.auth = auth;
            this.navigation = navigation;

            LoginCommand = new Command(async () => await LoginAsync());
            CancelCommand = new Command(async () => await navigation.GoBackAsync());
        }

        public string Username
        {
            get => username;
            set => SetProperty(ref username, value);
        }

        public string Password
        {
            get => password;
            set => SetProperty(ref password, value);
        }

        public string ErrorMessage
        {
            get => errorMessage;
            private set => SetProperty(ref errorMessage, value);
        }

        public bool IsBusy
        {
            get => isBusy;
            private set
            {
                if (SetProperty(ref isBusy, value))
                {
                    OnPropertyChanged(nameof(IsNotBusy));
                }
            }
        }

        public bool IsNotBusy => !IsBusy;

        public Command LoginCommand { get; }

        public Command CancelCommand { get; }

        private async Task LoginAsync()
        {
            if (IsBusy)
            {
                return;
            }

            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
            {
                ErrorMessage = "Enter your username and password.";
                return;
            }

            IsBusy = true;

            try
            {
                var result = await auth.LoginAsync(Username, Password);

                if (!result.IsSuccess)
                {
                    ErrorMessage = result.FullMessage;
                    return;
                }

                // Never keep the password around once it has been used.
                Password = string.Empty;
                await navigation.GoBackAsync();
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
