using Microsoft.EntityFrameworkCore;

namespace FitnessTracker.Api.Database;

public static class DatabaseStartup
{
    /// <summary>
    /// Applies pending EF Core migrations. The SQL Server container can take a while to accept connections after
    /// "docker compose up", so a few retries are made before giving up.
    /// </summary>
    public static async Task MigrateAsync(IServiceProvider services, ILogger logger, int maxAttempts = 10)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var scope = services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<FitnessDbContext>();
                await db.Database.MigrateAsync();

                logger.LogInformation("Database is up to date (migrations applied).");
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(
                    "Database is not ready (attempt {Attempt} of {MaxAttempts}): {Reason}",
                    attempt, maxAttempts, ex.Message);

                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }
}
