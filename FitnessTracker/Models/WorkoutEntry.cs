using System;
using System.Collections.Generic;
using System.Text;

namespace FitnessTracker.Models
{
    public class WorkoutEntry
    {
        public int Id { get; set; }

        public DateTime CurrentDate { get; set; } = DateTime.Now;

        public int Duration { get; set; }

        public string ActivityType { get; set; } = string.Empty;

        public int Sets { get; set; }

        public int Reps { get; set; }

        public double Weight { get; set; }

        public IntensityLevel IntensityLevel { get; set; }

        public int CaloriesBurned { get; set; }

        public bool IsRecurring { get; set; }

        public Frequency Frequency { get; set; }

        public bool HasReminder { get; set; }

        public DateTime ReminderDateTime { get; set; }

        // ---- Offline-first sync fields ----

        /// <summary>Stable identity created on the device; survives before the server assigns an id.</summary>
        public Guid ClientId { get; set; } = Guid.NewGuid();

        public SyncStatus SyncStatus { get; set; } = SyncStatus.Pending;

        /// <summary>The id the API assigned once the workout was accepted.</summary>
        public int? ServerId { get; set; }

        /// <summary>Why the API refused the workout (only set when Rejected).</summary>
        public string? SyncError { get; set; }

        public DateTime? SyncedAtUtc { get; set; }

        // ---- Photo (device hardware feature) ----

        /// <summary>Absolute path of the photo copy kept in the app's data folder.</summary>
        public string? PhotoPath { get; set; }

        // ---- Display helpers (computed, not stored) ----

        public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoPath);

        public bool IsPending => SyncStatus == SyncStatus.Pending;

        public bool IsSynced => SyncStatus == SyncStatus.Synced;

        public bool IsRejected => SyncStatus == SyncStatus.Rejected;

        public string SyncLabel => SyncStatus switch
        {
            SyncStatus.Synced => "Synced",
            SyncStatus.Rejected => string.IsNullOrWhiteSpace(SyncError)
                ? "Not accepted by the server"
                : $"Not accepted: {SyncError}",
            _ => "Saved on this device, waiting to sync"
        };

    }

    public enum IntensityLevel
    {
        Low,
        Medium,
        High
    }

    public enum Frequency
    {
        Daily,
        Weekly,
        Monthly
    }

}
