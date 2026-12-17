using FitnessTracker.Services;
using FitnessTracker.Services.Api;
using FitnessTracker.Services.Auth;
using FitnessTracker.Services.Interfaces;
using FitnessTracker.Services.Sync;
using FitnessTracker.ViewModels;
using FitnessTracker.Views;
using Microsoft.Extensions.Logging;
using FitnessTracker.Data;
using Microsoft.EntityFrameworkCore;

namespace FitnessTracker
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.Services.AddSingleton<IDataService, MockDataService>();

            // Register the FitnessTrackerDbContext with a SQLite database in the app's data directory
            builder.Services.AddDbContextFactory<FitnessTrackerDbContext>(options => options.UseSqlite(
                $"Data Source={Path.Combine(FileSystem.AppDataDirectory, "fitness-tracker.db3")}"));

            builder.Services.AddSingleton<IWorkoutGoalStore, WorkoutGoalStore>();

            // ---- API access: one HttpClient whose handler adds the Bearer token to every request ----
            builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
            builder.Services.AddSingleton(sp => new HttpClient(
                new AuthHeaderHandler(sp.GetRequiredService<ITokenStore>()) { InnerHandler = new HttpClientHandler() })
            {
                BaseAddress = new Uri(ApiConfig.BaseUrl),
                Timeout = TimeSpan.FromSeconds(15)
            });
            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddSingleton<IWorkoutApiService, WorkoutApiService>();
            builder.Services.AddSingleton<INavigationService, ShellNavigationService>();

            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<WorkoutListViewModel>();
            builder.Services.AddTransient<WorkoutListPage>();
            builder.Services.AddTransient<WorkoutDetailViewModel>();
            builder.Services.AddTransient<WorkoutDetailPage>();
            builder.Services.AddTransient<WorkoutEditViewModel>();
            builder.Services.AddTransient<WorkoutEditPage>();

            // ---- Final project: offline-first Quick Log, synced through the same authenticated HttpClient ----
            builder.Services.AddSingleton<IWorkoutLocalStore, WorkoutLocalStore>();
            builder.Services.AddSingleton<INetworkStatus, MauiNetworkStatus>();
            builder.Services.AddSingleton<IWorkoutApiClient, WorkoutApiClient>();
            builder.Services.AddSingleton<ISyncService, SyncService>();

            // Device hardware: camera and photo library.
            builder.Services.AddSingleton<IPhotoService, PhotoService>();

            builder.Services.AddTransient<WorkoutLogViewModel>();

            builder.Services.AddTransient<WorkoutLogPage>();

            builder.Services.AddTransient<FoodLogViewModel>();

            builder.Services.AddTransient<FoodLogPage>();

            builder.Services.AddTransient<DietLogViewModel>();
            builder.Services.AddTransient<DietLogPage>();

            builder.Services.AddTransient<GoalsViewModel>();

            builder.Services.AddTransient<GoalsPage>();



#if DEBUG
            builder.Logging.AddDebug();
#endif

            var app = builder.Build();

            // Create the local schema before pages request workout goals.
            using (var scope = app.Services.CreateScope())
            {
                var factory = scope.ServiceProvider
                    .GetRequiredService<IDbContextFactory<FitnessTrackerDbContext>>();

                using var context = factory.CreateDbContext();
                // Creates the tables and adds columns that newer versions of the app need.
                DatabaseInitializer.Initialize(context);
            }

            return app;
        }
    }
}
