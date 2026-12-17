using FitnessTracker.Data;
using FitnessTracker.Models;
using FitnessTracker.Services;
using Xunit;

namespace FitnessTracker.Tests;

public class WorkoutEntryTests
{
    [Fact]
    public void New_workouts_start_pending_with_their_own_id()
    {
        var a = new WorkoutEntry();
        var b = new WorkoutEntry();

        Assert.Equal(SyncStatus.Pending, a.SyncStatus);
        Assert.True(a.IsPending);
        Assert.NotEqual(Guid.Empty, a.ClientId);
        Assert.NotEqual(a.ClientId, b.ClientId);
    }

    [Fact]
    public void Status_flags_follow_the_sync_status()
    {
        var w = new WorkoutEntry { SyncStatus = SyncStatus.Synced };
        Assert.True(w.IsSynced);
        Assert.False(w.IsPending);
        Assert.False(w.IsRejected);

        w.SyncStatus = SyncStatus.Rejected;
        Assert.True(w.IsRejected);
        Assert.False(w.IsSynced);
    }

    [Fact]
    public void Labels_describe_each_state()
    {
        Assert.Contains("waiting", new WorkoutEntry().SyncLabel);
        Assert.Equal("Synced", new WorkoutEntry { SyncStatus = SyncStatus.Synced }.SyncLabel);
        Assert.Contains("Duplicate", new WorkoutEntry { SyncStatus = SyncStatus.Rejected, SyncError = "Duplicate" }.SyncLabel);
        Assert.Equal("Not accepted by the server", new WorkoutEntry { SyncStatus = SyncStatus.Rejected }.SyncLabel);
    }

    [Fact]
    public void HasPhoto_is_true_only_when_a_path_is_present()
    {
        Assert.False(new WorkoutEntry().HasPhoto);
        Assert.False(new WorkoutEntry { PhotoPath = "  " }.HasPhoto);
        Assert.True(new WorkoutEntry { PhotoPath = "/data/photo.jpg" }.HasPhoto);
    }
}

public class PhotoPathsTests
{
    private static readonly Guid Id = Guid.Parse("11111111-2222-3333-4444-555555555555");

    [Theory]
    [InlineData("IMG_001.JPG", ".jpg")]
    [InlineData("photo.png", ".png")]
    [InlineData("shot.HEIC", ".heic")]
    public void Known_image_extensions_are_kept_in_lower_case(string original, string extension)
    {
        Assert.Equal("11111111222233334444555555555555" + extension, PhotoPaths.CreateFileName(original, Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no-extension")]
    [InlineData("script.exe")]
    [InlineData("../../evil.dll")]
    public void Anything_else_becomes_jpg_and_the_original_name_is_never_used(string? original)
    {
        var name = PhotoPaths.CreateFileName(original, Id);

        Assert.EndsWith(".jpg", name);
        Assert.DoesNotContain("evil", name);
        Assert.DoesNotContain("/", name);
        Assert.DoesNotContain("..", name);
    }

    [Fact]
    public void Different_photos_get_different_names()
    {
        Assert.NotEqual(
            PhotoPaths.CreateFileName("a.jpg", Guid.NewGuid()),
            PhotoPaths.CreateFileName("a.jpg", Guid.NewGuid()));
    }
}

public class DatabaseUpgradeTests
{
    private static readonly string[] OldColumns =
    [
        "Id", "CurrentDate", "Duration", "ActivityType", "Sets", "Reps", "Weight", "IntensityLevel",
        "CaloriesBurned", "IsRecurring", "Frequency", "HasReminder", "ReminderDateTime"
    ];

    [Fact]
    public void An_old_table_gets_every_new_column_added()
    {
        var statements = DatabaseInitializer.GetUpgradeStatements(OldColumns);

        Assert.Equal(6, statements.Count);
        Assert.Contains(statements, s => s.Contains("\"ClientId\""));
        Assert.Contains(statements, s => s.Contains("\"SyncStatus\""));
        Assert.Contains(statements, s => s.Contains("\"ServerId\""));
        Assert.Contains(statements, s => s.Contains("\"SyncError\""));
        Assert.Contains(statements, s => s.Contains("\"SyncedAtUtc\""));
        Assert.Contains(statements, s => s.Contains("\"PhotoPath\""));
    }

    [Fact]
    public void A_current_table_needs_no_changes()
    {
        var current = OldColumns.Concat(["ClientId", "SyncStatus", "ServerId", "SyncError", "SyncedAtUtc", "PhotoPath"]);

        Assert.Empty(DatabaseInitializer.GetUpgradeStatements(current));
    }

    [Fact]
    public void Only_the_missing_columns_are_added_and_names_are_case_insensitive()
    {
        var partly = OldColumns.Concat(["clientid", "SYNCSTATUS"]);

        var statements = DatabaseInitializer.GetUpgradeStatements(partly);

        Assert.Equal(4, statements.Count);
        Assert.DoesNotContain(statements, s => s.Contains("\"ClientId\""));
    }

    [Fact]
    public void A_missing_table_is_left_to_EnsureCreated()
    {
        Assert.Empty(DatabaseInitializer.GetUpgradeStatements([]));
    }
}
