using FitnessTracker.Models;
using FitnessTracker.Models.Api;
using Xunit;

namespace FitnessTracker.Tests;

/// <summary>How the Workouts tab combines the API's workouts with the ones saved on the phone.</summary>
public class WorkoutListMergerTests
{
    private static WorkoutDto Server(int id, string activity, int day) => new()
    {
        Id = id,
        ActivityType = activity,
        CurrentDate = new DateTime(2026, 12, day),
        Duration = 30
    };

    private static WorkoutEntry Phone(string activity, int day, SyncStatus status, int? serverId = null, string? photo = null) => new()
    {
        ActivityType = activity,
        CurrentDate = new DateTime(2026, 12, day),
        Duration = 20,
        SyncStatus = status,
        ServerId = serverId,
        PhotoPath = photo
    };

    [Fact]
    public void Unsynced_phone_workouts_come_first_then_server_workouts_newest_first()
    {
        var rows = WorkoutListMerger.Merge(
            [Server(1, "Run", 10), Server(2, "Swim", 12)],
            [Phone("Bike", 5, SyncStatus.Pending)]);

        Assert.Equal(new[] { "Bike", "Swim", "Run" }, rows.Select(r => r.ActivityType));
        Assert.True(rows[0].IsPending);
        Assert.False(rows[0].IsOnServer);
    }

    [Fact]
    public void A_synced_phone_workout_appears_once_with_its_photo()
    {
        var rows = WorkoutListMerger.Merge(
            [Server(7, "Run", 10)],
            [Phone("Run", 10, SyncStatus.Synced, serverId: 7, photo: "/data/p.jpg")]);

        var row = Assert.Single(rows);
        Assert.Equal(7, row.ServerId);
        Assert.True(row.HasPhoto);
        Assert.True(row.IsSynced);
    }

    [Fact]
    public void Server_only_workouts_show_no_sync_badge()
    {
        var row = Assert.Single(WorkoutListMerger.Merge([Server(3, "Yoga", 9)], []));

        Assert.Null(row.SyncStatus);
        Assert.False(row.IsPending || row.IsSynced || row.IsRejected);
        Assert.False(row.HasPhoto);
    }

    [Fact]
    public void Rejected_phone_workouts_stay_visible_with_the_reason()
    {
        var rejected = Phone("Run", 10, SyncStatus.Rejected);
        rejected.SyncError = "Duplicate workout";

        var row = Assert.Single(WorkoutListMerger.Merge([], [rejected]));

        Assert.True(row.IsRejected);
        Assert.Contains("Duplicate workout", row.SyncLabel);
    }

    [Fact]
    public void A_synced_workout_deleted_on_the_server_is_not_shown()
    {
        var rows = WorkoutListMerger.Merge([], [Phone("Run", 10, SyncStatus.Synced, serverId: 99)]);

        Assert.Empty(rows);
    }

    [Fact]
    public void Offline_shows_everything_on_the_phone_and_keeps_server_ids_of_synced_ones()
    {
        var rows = WorkoutListMerger.PhoneOnly(
        [
            Phone("Run", 10, SyncStatus.Synced, serverId: 7),
            Phone("Bike", 11, SyncStatus.Pending)
        ]);

        Assert.Equal(new[] { "Bike", "Run" }, rows.Select(r => r.ActivityType));
        Assert.Null(rows[0].ServerId);
        Assert.Equal(7, rows[1].ServerId);
    }
}
