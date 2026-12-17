using FitnessTracker.Models.Api;

namespace FitnessTracker.Models
{
    /// <summary>
    /// One row on the Workouts tab. It comes from the API, from the phone's own log (Quick Log), or from both
    /// when a phone workout has already been synced (then the API copy is shown with the phone's photo).
    /// </summary>
    public sealed class WorkoutListItem
    {
        /// <summary>The API id. Null while the workout only exists on the phone.</summary>
        public int? ServerId { get; init; }

        public string ActivityType { get; init; } = string.Empty;

        public DateTime CurrentDate { get; init; }

        public int Duration { get; init; }

        public IntensityLevel IntensityLevel { get; init; }

        public int CaloriesBurned { get; init; }

        public string? PhotoPath { get; init; }

        /// <summary>Only set for phone workouts; API-only rows show no badge.</summary>
        public SyncStatus? SyncStatus { get; init; }

        public string SyncLabel { get; init; } = string.Empty;

        public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoPath);

        public bool IsPending => SyncStatus == Models.SyncStatus.Pending;

        public bool IsSynced => SyncStatus == Models.SyncStatus.Synced;

        public bool IsRejected => SyncStatus == Models.SyncStatus.Rejected;

        public bool IsOnServer => ServerId.HasValue;

        public string Summary =>
            $"{CurrentDate:MMM d, yyyy}  |  {Duration} min  |  {IntensityLevel}  |  {CaloriesBurned} kcal";

        public static WorkoutListItem FromServer(WorkoutDto dto, WorkoutEntry? local) => new()
        {
            ServerId = dto.Id,
            ActivityType = dto.ActivityType,
            CurrentDate = dto.CurrentDate,
            Duration = dto.Duration,
            IntensityLevel = dto.IntensityLevel,
            CaloriesBurned = dto.CaloriesBurned,
            PhotoPath = local?.PhotoPath,
            SyncStatus = local?.SyncStatus,
            SyncLabel = local?.SyncLabel ?? string.Empty
        };

        public static WorkoutListItem FromPhone(WorkoutEntry local) => new()
        {
            ServerId = local.IsSynced ? local.ServerId : null,
            ActivityType = local.ActivityType,
            CurrentDate = local.CurrentDate,
            Duration = local.Duration,
            IntensityLevel = local.IntensityLevel,
            CaloriesBurned = local.CaloriesBurned,
            PhotoPath = local.PhotoPath,
            SyncStatus = local.SyncStatus,
            SyncLabel = local.SyncLabel
        };
    }

    /// <summary>Builds the Workouts tab list. Kept free of MAUI so it can be unit tested.</summary>
    public static class WorkoutListMerger
    {
        /// <summary>
        /// Server reachable: phone workouts that are not on the server yet (waiting or not accepted) first,
        /// then every server workout, newest first. A synced phone workout is matched to its server copy by
        /// ServerId, so it appears once and keeps its photo.
        /// </summary>
        public static IReadOnlyList<WorkoutListItem> Merge(IEnumerable<WorkoutDto> server, IEnumerable<WorkoutEntry> phone)
        {
            var phoneList = phone.ToList();

            var syncedByServerId = phoneList
                .Where(w => w.IsSynced && w.ServerId.HasValue)
                .GroupBy(w => w.ServerId!.Value)
                .ToDictionary(g => g.Key, g => g.First());

            var notOnServer = phoneList
                .Where(w => !w.IsSynced)
                .OrderByDescending(w => w.CurrentDate)
                .Select(WorkoutListItem.FromPhone);

            var fromServer = server
                .OrderByDescending(w => w.CurrentDate)
                .ThenByDescending(w => w.Id)
                .Select(dto => WorkoutListItem.FromServer(dto, syncedByServerId.GetValueOrDefault(dto.Id)));

            return notOnServer.Concat(fromServer).ToList();
        }

        /// <summary>Server unreachable: show everything saved on the phone so the tab is still useful offline.</summary>
        public static IReadOnlyList<WorkoutListItem> PhoneOnly(IEnumerable<WorkoutEntry> phone) =>
            phone.OrderByDescending(w => w.CurrentDate)
                 .Select(WorkoutListItem.FromPhone)
                 .ToList();
    }
}
