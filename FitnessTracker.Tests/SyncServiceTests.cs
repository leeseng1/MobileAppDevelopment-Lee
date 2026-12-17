using FitnessTracker.Models;
using FitnessTracker.Services.Sync;
using Xunit;

namespace FitnessTracker.Tests;

public class SyncServiceTests
{
    private readonly FakeStore store = new();
    private readonly FakeApi api = new();
    private readonly FakeNetwork network = new();
    private readonly SyncService sync;

    public SyncServiceTests()
    {
        sync = new SyncService(store, api, network);
    }

    [Fact]
    public async Task Offline_sends_nothing_and_keeps_workouts_pending()
    {
        store.Add();
        store.Add();
        network.SimulateOffline = true;

        var result = await sync.SyncPendingAsync();

        Assert.True(result.WasOffline);
        Assert.Equal(2, result.Remaining);
        Assert.Empty(api.SentIds);
        Assert.All(store.Items, w => Assert.Equal(SyncStatus.Pending, w.SyncStatus));
    }

    [Fact]
    public async Task Device_without_internet_is_treated_as_offline()
    {
        store.Add();
        network.DeviceOnline = false;

        var result = await sync.SyncPendingAsync();

        Assert.True(result.WasOffline);
        Assert.Empty(api.SentIds);
    }

    [Fact]
    public async Task Online_sync_sends_oldest_first_and_marks_each_one_synced()
    {
        var first = store.Add("Running");
        var second = store.Add("Cycling");

        var result = await sync.SyncPendingAsync();

        Assert.Equal(new[] { first.Id, second.Id }, api.SentIds);
        Assert.Equal(2, result.Synced);
        Assert.Equal(0, result.Remaining);
        Assert.True(result.AllSynced);
        Assert.All(store.Items, w => Assert.Equal(SyncStatus.Synced, w.SyncStatus));
        Assert.NotNull(first.ServerId);
        Assert.NotEqual(first.ServerId, second.ServerId);
    }

    [Fact]
    public async Task Workouts_that_are_already_synced_are_not_sent_again()
    {
        store.Add("Running", SyncStatus.Synced);
        var pending = store.Add("Cycling");

        await sync.SyncPendingAsync();

        Assert.Equal(new[] { pending.Id }, api.SentIds);
    }

    [Fact]
    public async Task Nothing_pending_means_nothing_sent_and_not_a_success_flash()
    {
        store.Add("Running", SyncStatus.Synced);

        var result = await sync.SyncPendingAsync();

        Assert.Empty(api.SentIds);
        Assert.Equal(0, result.Attempted);
        Assert.False(result.AllSynced);
    }

    [Fact]
    public async Task Rejected_workout_is_marked_rejected_and_the_rest_still_sync()
    {
        var duplicate = store.Add("Running");
        var ok = store.Add("Cycling");
        api.Respond = w => w.Id == duplicate.Id
            ? ApiSendResult.Rejected("Duplicate")
            : ApiSendResult.Success(7);

        var result = await sync.SyncPendingAsync();

        Assert.Equal(SyncStatus.Rejected, duplicate.SyncStatus);
        Assert.Equal("Duplicate", duplicate.SyncError);
        Assert.Equal(SyncStatus.Synced, ok.SyncStatus);
        Assert.Equal(1, result.Synced);
        Assert.Equal(1, result.Rejected);
        Assert.Equal(0, result.Remaining);
        Assert.False(result.AllSynced);
    }

    [Fact]
    public async Task Rejected_workouts_are_not_retried_on_the_next_sync()
    {
        var bad = store.Add("Running");
        api.Respond = _ => ApiSendResult.Rejected("Nope");

        await sync.SyncPendingAsync();
        api.SentIds.Clear();
        await sync.SyncPendingAsync();

        Assert.Empty(api.SentIds);
        Assert.Equal(SyncStatus.Rejected, bad.SyncStatus);
    }

    [Fact]
    public async Task Temporary_failure_stops_the_run_and_leaves_the_rest_pending()
    {
        var a = store.Add("Running");
        var b = store.Add("Cycling");
        var c = store.Add("Swimming");
        api.Respond = w => w.Id == b.Id
            ? ApiSendResult.Transient("Could not reach the server.")
            : ApiSendResult.Success(1);

        var result = await sync.SyncPendingAsync();

        Assert.Equal(new[] { a.Id, b.Id }, api.SentIds); // c was never attempted
        Assert.Equal(SyncStatus.Synced, a.SyncStatus);
        Assert.Equal(SyncStatus.Pending, b.SyncStatus);
        Assert.Equal(SyncStatus.Pending, c.SyncStatus);
        Assert.Equal(2, result.Remaining);
        Assert.Equal("Could not reach the server.", result.Error);
        Assert.False(result.AllSynced);
    }

    [Fact]
    public async Task Failed_workouts_sync_on_a_later_attempt_once_the_server_is_back()
    {
        var w = store.Add();
        api.Respond = _ => ApiSendResult.Transient("down");
        await sync.SyncPendingAsync();
        Assert.Equal(SyncStatus.Pending, w.SyncStatus);

        api.Respond = null; // server is back
        var result = await sync.SyncPendingAsync();

        Assert.Equal(SyncStatus.Synced, w.SyncStatus);
        Assert.True(result.AllSynced);
    }

    [Fact]
    public async Task Going_back_online_syncs_what_was_saved_while_offline()
    {
        network.SimulateOffline = true;
        store.Add("Running");
        store.Add("Cycling");
        await sync.SyncPendingAsync();
        Assert.Empty(api.SentIds);

        network.SimulateOffline = false;
        var result = await sync.SyncPendingAsync();

        Assert.Equal(2, result.Synced);
        Assert.Equal(2, api.SentIds.Count);
    }

    [Fact]
    public async Task A_second_sync_started_while_one_is_running_does_nothing()
    {
        store.Add();
        var gate = new TaskCompletionSource();
        api.Gate = gate.Task;

        var first = sync.SyncPendingAsync();
        var second = await sync.SyncPendingAsync();

        Assert.True(second.WasAlreadyRunning);

        gate.SetResult();
        var firstResult = await first;

        Assert.Equal(1, firstResult.Synced);
        Assert.Equal(1, api.SentIds.Count); // sent exactly once
    }

    [Fact]
    public async Task Sync_can_run_again_after_the_previous_one_finished()
    {
        store.Add();
        await sync.SyncPendingAsync();

        store.Add();
        var result = await sync.SyncPendingAsync();

        Assert.False(result.WasAlreadyRunning);
        Assert.Equal(1, result.Synced);
    }
}
