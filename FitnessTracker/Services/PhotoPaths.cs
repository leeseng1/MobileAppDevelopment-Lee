namespace FitnessTracker.Services
{
    /// <summary>Decides where and under what name a workout photo is stored.</summary>
    public static class PhotoPaths
    {
        public const string FolderName = "workout-photos";

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".heic", ".webp", ".gif"
        };

        /// <summary>
        /// Builds a safe, unique file name. The original name is never used (it may contain odd characters or
        /// path pieces); only a known image extension is kept, otherwise ".jpg".
        /// </summary>
        public static string CreateFileName(string? originalFileName, Guid id)
        {
            var extension = string.IsNullOrWhiteSpace(originalFileName)
                ? string.Empty
                : Path.GetExtension(originalFileName.Trim());

            if (!AllowedExtensions.Contains(extension))
            {
                extension = ".jpg";
            }

            return $"{id:N}{extension.ToLowerInvariant()}";
        }
    }
}
