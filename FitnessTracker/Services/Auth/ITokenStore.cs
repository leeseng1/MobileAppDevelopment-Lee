namespace FitnessTracker.Services.Auth
{
    /// <summary>Where the JWT is kept between app launches.</summary>
    public interface ITokenStore
    {
        Task<StoredToken?> GetAsync();

        Task SaveAsync(StoredToken token);

        Task ClearAsync();
    }

    public sealed record StoredToken(string Token, DateTime ExpiresAtUtc, string Username)
    {
        public bool IsExpired(DateTime utcNow) => ExpiresAtUtc <= utcNow;
    }
}
