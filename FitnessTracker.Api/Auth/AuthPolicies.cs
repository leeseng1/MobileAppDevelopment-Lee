namespace FitnessTracker.Api.Auth;

public static class AuthPolicies
{
    /// <summary>Applied to POST, PUT and DELETE. GETs have no policy and stay public.</summary>
    public const string Write = "WriteAccess";
}
