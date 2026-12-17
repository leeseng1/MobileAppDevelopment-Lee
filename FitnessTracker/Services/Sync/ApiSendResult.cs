namespace FitnessTracker.Services.Sync
{
    public enum ApiSendOutcome
    {
        /// <summary>The server stored the workout.</summary>
        Success,

        /// <summary>The server refused it for good (bad data or duplicate). Retrying will not help.</summary>
        Rejected,

        /// <summary>The server could not be reached or had a temporary problem. Try again later.</summary>
        Transient
    }

    public sealed record ApiSendResult(ApiSendOutcome Outcome, int? ServerId = null, string? Error = null)
    {
        public static ApiSendResult Success(int serverId) => new(ApiSendOutcome.Success, serverId);

        public static ApiSendResult Rejected(string error) => new(ApiSendOutcome.Rejected, null, error);

        public static ApiSendResult Transient(string error) => new(ApiSendOutcome.Transient, null, error);
    }
}
