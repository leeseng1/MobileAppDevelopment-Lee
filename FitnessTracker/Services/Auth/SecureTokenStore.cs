using System.Text.Json;

namespace FitnessTracker.Services.Auth
{
    /// <summary>
    /// Keeps the token in SecureStorage (Android Keystore, iOS Keychain, Windows data protection), never in
    /// plain preferences or files. If SecureStorage is unavailable on a platform, the token is kept in memory
    /// only, so the app still works and the user simply logs in again after a restart.
    /// </summary>
    public sealed class SecureTokenStore : ITokenStore
    {
        private const string Key = "fitness_auth_token";

        private StoredToken? memory;

        public async Task<StoredToken?> GetAsync()
        {
            if (memory is not null)
            {
                return memory;
            }

            try
            {
                var json = await SecureStorage.Default.GetAsync(Key);
                memory = string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<StoredToken>(json);
            }
            catch (Exception)
            {
                // Secure storage not available, or the stored value is damaged: act as logged out.
                memory = null;
            }

            return memory;
        }

        public async Task SaveAsync(StoredToken token)
        {
            memory = token;

            try
            {
                await SecureStorage.Default.SetAsync(Key, JsonSerializer.Serialize(token));
            }
            catch (Exception)
            {
                // Keep the in-memory copy so this session still works.
            }
        }

        public Task ClearAsync()
        {
            memory = null;

            try
            {
                SecureStorage.Default.Remove(Key);
            }
            catch (Exception)
            {
                // Nothing to remove, or storage unavailable.
            }

            return Task.CompletedTask;
        }
    }
}
