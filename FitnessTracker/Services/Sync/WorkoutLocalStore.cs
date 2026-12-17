using FitnessTracker.Data;
using FitnessTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace FitnessTracker.Services.Sync
{
    /// <summary>SQLite-backed workout log (Entity Framework Core).</summary>
    public sealed class WorkoutLocalStore(IDbContextFactory<FitnessTrackerDbContext> contextFactory) : IWorkoutLocalStore
    {
        public async Task<IReadOnlyList<WorkoutEntry>> GetAllAsync()
        {
            await using var context = await contextFactory.CreateDbContextAsync();

            // The log is small, so sort in memory. Id is the tie-breaker so two workouts saved at the
            // same moment keep a stable order.
            var all = await context.WorkoutEntries.AsNoTracking().ToListAsync();
            return all.OrderByDescending(w => w.CurrentDate).ThenByDescending(w => w.Id).ToList();
        }

        public async Task<IReadOnlyList<WorkoutEntry>> GetPendingAsync()
        {
            await using var context = await contextFactory.CreateDbContextAsync();

            var pending = await context.WorkoutEntries
                .AsNoTracking()
                .Where(w => w.SyncStatus == SyncStatus.Pending)
                .ToListAsync();

            return pending.OrderBy(w => w.Id).ToList();
        }

        public async Task AddAsync(WorkoutEntry workout)
        {
            ArgumentNullException.ThrowIfNull(workout);

            await using var context = await contextFactory.CreateDbContextAsync();

            context.WorkoutEntries.Add(workout);
            await context.SaveChangesAsync();
        }

        public async Task MarkSyncedAsync(int id, int serverId)
        {
            await using var context = await contextFactory.CreateDbContextAsync();

            var stored = await context.WorkoutEntries.SingleOrDefaultAsync(w => w.Id == id)
                ?? throw new InvalidOperationException($"Workout {id} not found.");

            stored.SyncStatus = SyncStatus.Synced;
            stored.ServerId = serverId;
            stored.SyncError = null;
            stored.SyncedAtUtc = DateTime.UtcNow;

            await context.SaveChangesAsync();
        }

        public async Task MarkRejectedAsync(int id, string error)
        {
            await using var context = await contextFactory.CreateDbContextAsync();

            var stored = await context.WorkoutEntries.SingleOrDefaultAsync(w => w.Id == id)
                ?? throw new InvalidOperationException($"Workout {id} not found.");

            stored.SyncStatus = SyncStatus.Rejected;
            stored.SyncError = error;

            await context.SaveChangesAsync();
        }
    }
}
