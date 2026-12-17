using FitnessTracker.Models;
using FitnessTracker.Services.Auth;
using FitnessTracker.Services.Sync;

namespace FitnessTracker.Tests;

/// <summary>In-memory stand-in for the SQLite store.</summary>
internal sealed class FakeStore : IWorkoutLocalStore
{
    private int nextId = 1;

    public List<WorkoutEntry> Items { get; } = [];

    public WorkoutEntry Add(string activity = "Running", SyncStatus status = SyncStatus.Pending)
    {
        var entry = new WorkoutEntry { Id = nextId++, ActivityType = activity, Duration = 30, SyncStatus = status };
        Items.Add(entry);
        return entry;
    }

    public Task<IReadOnlyList<WorkoutEntry>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<WorkoutEntry>>(Items.OrderByDescending(w => w.Id).ToList());

    public Task<IReadOnlyList<WorkoutEntry>> GetPendingAsync() =>
        Task.FromResult<IReadOnlyList<WorkoutEntry>>(Items.Where(w => w.IsPending).OrderBy(w => w.Id).ToList());

    public Task AddAsync(WorkoutEntry workout)
    {
        workout.Id = nextId++;
        Items.Add(workout);
        return Task.CompletedTask;
    }

    public Task MarkSyncedAsync(int id, int serverId)
    {
        var item = Items.Single(w => w.Id == id);
        item.SyncStatus = SyncStatus.Synced;
        item.ServerId = serverId;
        return Task.CompletedTask;
    }

    public Task MarkRejectedAsync(int id, string error)
    {
        var item = Items.Single(w => w.Id == id);
        item.SyncStatus = SyncStatus.Rejected;
        item.SyncError = error;
        return Task.CompletedTask;
    }
}

/// <summary>Scriptable API: decides the answer per workout and records what was sent.</summary>
internal sealed class FakeApi : IWorkoutApiClient
{
    private int nextServerId = 100;

    public List<int> SentIds { get; } = [];

    public Func<WorkoutEntry, ApiSendResult>? Respond { get; set; }

    /// <summary>When set, the call waits for this task (used to test overlapping syncs).</summary>
    public Task? Gate { get; set; }

    public async Task<ApiSendResult> CreateWorkoutAsync(WorkoutEntry workout, CancellationToken ct = default)
    {
        SentIds.Add(workout.Id);

        if (Gate is not null)
        {
            await Gate;
        }

        return Respond?.Invoke(workout) ?? ApiSendResult.Success(nextServerId++);
    }
}

internal sealed class FakeNetwork : INetworkStatus
{
    private bool simulateOffline;

    public bool DeviceOnline { get; set; } = true;

    public bool IsOnline => DeviceOnline && !simulateOffline;

    public bool SimulateOffline
    {
        get => simulateOffline;
        set
        {
            simulateOffline = value;
            OnlineChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? OnlineChanged;
}

/// <summary>In-memory stand-in for SecureTokenStore.</summary>
internal sealed class MemoryTokenStore : ITokenStore
{
    public StoredToken? Current { get; private set; }

    public int ClearCount { get; private set; }

    public Task<StoredToken?> GetAsync() => Task.FromResult(Current);

    public Task SaveAsync(StoredToken token)
    {
        Current = token;
        return Task.CompletedTask;
    }

    public Task ClearAsync()
    {
        Current = null;
        ClearCount++;
        return Task.CompletedTask;
    }
}
