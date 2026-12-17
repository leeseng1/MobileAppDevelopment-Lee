using FitnessTracker.Data;
using FitnessTracker.Models;
using FitnessTracker.Services.Sync;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FitnessTracker.Tests;

/// <summary>Gives each test its own throw-away in-memory SQLite database.</summary>
internal sealed class TestDbFactory : IDbContextFactory<FitnessTrackerDbContext>, IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public TestDbFactory()
    {
        connection.Open();
        using var context = CreateDbContext();
        DatabaseInitializer.Initialize(context);
    }

    public FitnessTrackerDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<FitnessTrackerDbContext>().UseSqlite(connection).Options);

    public void Dispose() => connection.Dispose();
}

public class WorkoutLocalStoreTests : IDisposable
{
    private readonly TestDbFactory factory = new();
    private readonly WorkoutLocalStore store;

    public WorkoutLocalStoreTests()
    {
        store = new WorkoutLocalStore(factory);
    }

    public void Dispose() => factory.Dispose();

    private static WorkoutEntry NewWorkout(string activity, DateTime? date = null) => new()
    {
        ActivityType = activity,
        Duration = 30,
        CaloriesBurned = 200,
        CurrentDate = date ?? new DateTime(2026, 12, 16, 8, 0, 0)
    };

    [Fact]
    public async Task Added_workout_gets_an_id_and_starts_pending()
    {
        var workout = NewWorkout("Running");

        await store.AddAsync(workout);

        Assert.True(workout.Id > 0);
        var all = await store.GetAllAsync();
        Assert.Single(all);
        Assert.Equal(SyncStatus.Pending, all[0].SyncStatus);
    }

    [Fact]
    public async Task Photo_path_and_client_id_survive_a_round_trip()
    {
        var workout = NewWorkout("Running");
        workout.PhotoPath = "/data/photos/a.jpg";
        await store.AddAsync(workout);

        var loaded = (await store.GetAllAsync()).Single();

        Assert.Equal("/data/photos/a.jpg", loaded.PhotoPath);
        Assert.Equal(workout.ClientId, loaded.ClientId);
        Assert.True(loaded.HasPhoto);
    }

    [Fact]
    public async Task All_workouts_come_back_newest_first()
    {
        await store.AddAsync(NewWorkout("Old", new DateTime(2026, 12, 1)));
        await store.AddAsync(NewWorkout("New", new DateTime(2026, 12, 15)));

        var all = await store.GetAllAsync();

        Assert.Equal("New", all[0].ActivityType);
        Assert.Equal("Old", all[1].ActivityType);
    }

    [Fact]
    public async Task Pending_list_excludes_synced_and_rejected_and_is_oldest_first()
    {
        var a = NewWorkout("A");
        var b = NewWorkout("B");
        var c = NewWorkout("C");
        var d = NewWorkout("D");
        foreach (var w in new[] { a, b, c, d })
        {
            await store.AddAsync(w);
        }

        await store.MarkSyncedAsync(b.Id, 5);
        await store.MarkRejectedAsync(c.Id, "dup");

        var pending = await store.GetPendingAsync();

        Assert.Equal(new[] { "A", "D" }, pending.Select(w => w.ActivityType).ToArray());
    }

    [Fact]
    public async Task Marking_synced_stores_the_server_id_and_clears_errors()
    {
        var w = NewWorkout("Running");
        await store.AddAsync(w);

        await store.MarkSyncedAsync(w.Id, 42);

        var loaded = (await store.GetAllAsync()).Single();
        Assert.Equal(SyncStatus.Synced, loaded.SyncStatus);
        Assert.Equal(42, loaded.ServerId);
        Assert.Null(loaded.SyncError);
        Assert.NotNull(loaded.SyncedAtUtc);
    }

    [Fact]
    public async Task Marking_rejected_stores_the_reason()
    {
        var w = NewWorkout("Running");
        await store.AddAsync(w);

        await store.MarkRejectedAsync(w.Id, "Duplicate");

        var loaded = (await store.GetAllAsync()).Single();
        Assert.Equal(SyncStatus.Rejected, loaded.SyncStatus);
        Assert.Equal("Duplicate", loaded.SyncError);
    }

    [Fact]
    public async Task Marking_an_unknown_workout_fails_loudly()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.MarkSyncedAsync(999, 1));
    }

    [Fact]
    public async Task Full_flow_offline_save_then_sync_updates_the_database()
    {
        var network = new FakeNetwork { SimulateOffline = true };
        var api = new FakeApi();
        var sync = new SyncService(store, api, network);

        await store.AddAsync(NewWorkout("Running"));
        await store.AddAsync(NewWorkout("Cycling"));

        var offline = await sync.SyncPendingAsync();
        Assert.True(offline.WasOffline);
        Assert.Equal(2, (await store.GetPendingAsync()).Count);

        network.SimulateOffline = false;
        var online = await sync.SyncPendingAsync();

        Assert.Equal(2, online.Synced);
        Assert.Empty(await store.GetPendingAsync());
        Assert.All(await store.GetAllAsync(), w => Assert.Equal(SyncStatus.Synced, w.SyncStatus));
    }
}
