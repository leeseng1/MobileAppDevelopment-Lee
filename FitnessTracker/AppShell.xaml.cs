using FitnessTracker.Views;

namespace FitnessTracker
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Pages that are pushed on top of the tabs. The names are the routes used in INavigationService.GoToAsync.
            Routing.RegisterRoute("login", typeof(LoginPage));
            Routing.RegisterRoute("workout-detail", typeof(WorkoutDetailPage));
            Routing.RegisterRoute("workout-edit", typeof(WorkoutEditPage));
            Routing.RegisterRoute("diet-log", typeof(DietLogPage));
        }
    }
}
