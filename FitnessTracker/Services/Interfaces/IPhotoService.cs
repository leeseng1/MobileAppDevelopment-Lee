
 // <summary>
// Camera and photo-library access (device hardware feature).
// </summary>
namespace FitnessTracker.Services.Interfaces
{
    /// <summary>Result of asking the user for a photo.</summary>
    public sealed record PhotoResult(string? Path, string? Error, bool Cancelled)
    {
        public bool Succeeded => Path is not null;

        public static PhotoResult Saved(string path) => new(path, null, false);

        public static PhotoResult UserCancelled() => new(null, null, true);

        public static PhotoResult Failed(string error) => new(null, error, false);
    }

    /// <summary>Camera and photo-library access (device hardware feature).</summary>
    public interface IPhotoService
    {
        /// <summary>True when this device has a camera the app can use.</summary>
        bool CanTakePhoto { get; }

        /// <summary>Opens the camera, then stores a copy of the picture in the app's data folder.</summary>
        Task<PhotoResult> TakePhotoAsync();

        /// <summary>Lets the user choose an existing picture, then stores a copy in the app's data folder.</summary>
        Task<PhotoResult> PickPhotoAsync();
    }
}
