using FitnessTracker.Models;

namespace FitnessTracker.Services.Sync
{
    /// <summary>
    /// Offline-first sync: the UI always saves to the local store; this service later pushes pending workouts
    /// to the API. Only one sync runs at a time.
    /// </summary>
    public sealed class SyncService(IWorkoutLocalStore store, IWorkoutApiClient api, INetworkStatus network) : ISyncService
    {
        private int running;

        public async Task<SyncResult> SyncPendingAsync(CancellationToken ct = default)
        {
            // Guard against overlapping runs (connectivity event + button tap at the same moment).
            if (Interlocked.CompareExchange(ref running, 1, 0) != 0)
            {
                return SyncResult.Busy;
            }

            try
            {
                var pending = await store.GetPendingAsync();

                if (!network.IsOnline)
                {
                    return SyncResult.Offline(pending.Count);
                }

                var synced = 0;
                var rejected = 0;
                string? error = null;

                foreach (var workout in pending)
                {
                    ct.ThrowIfCancellationRequested();

                    var result = await api.CreateWorkoutAsync(workout, ct);

                    if (result.Outcome == ApiSendOutcome.Success)
                    {
                        await store.MarkSyncedAsync(workout.Id, result.ServerId ?? 0);
                        synced++;
                    }
                    else if (result.Outcome == ApiSendOutcome.Rejected)
                    {
                        await store.MarkRejectedAsync(workout.Id, result.Error ?? "Rejected by the server.");
                        rejected++;
                    }
                    else
                    {
                        // The server (or network) is having trouble: keep the rest pending and try again later.
                        error = result.Error;
                        break;
                    }
                }

                var attempted = synced + rejected + (error is null ? 0 : 1);
                return new SyncResult(attempted, synced, rejected, pending.Count - synced - rejected, Error: error);
            }
            finally
            {
                Interlocked.Exchange(ref running, 0);
            }
        }
    }
}
