using FitnessTracker.Services.Interfaces;

namespace FitnessTracker.Services
{
    /// <summary>
    /// Uses MAUI's MediaPicker (camera + gallery). Photos are copied into the app's own data folder so the
    /// workout keeps its picture even if the original is later deleted from the gallery.
    /// </summary>
    public sealed class PhotoService : IPhotoService
    {
        public bool CanTakePhoto => MediaPicker.Default.IsCaptureSupported;

        public Task<PhotoResult> TakePhotoAsync()
        {
            if (!CanTakePhoto)
            {
                return Task.FromResult(PhotoResult.Failed("No camera is available on this device. Choose a photo instead."));
            }

            return RunAsync(() => MediaPicker.Default.CapturePhotoAsync());
        }

        public Task<PhotoResult> PickPhotoAsync() =>
            RunAsync(async () =>
            {
                var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });
                return photos?.FirstOrDefault();
            });

        private static async Task<PhotoResult> RunAsync(Func<Task<FileResult?>> getPhoto)
        {
            try
            {
                var file = await getPhoto();

                // null means the user closed the camera or picker without choosing anything.
                if (file is null)
                {
                    return PhotoResult.UserCancelled();
                }

                var folder = Path.Combine(FileSystem.AppDataDirectory, PhotoPaths.FolderName);
                Directory.CreateDirectory(folder);

                var destination = Path.Combine(folder, PhotoPaths.CreateFileName(file.FileName, Guid.NewGuid()));

                await using var source = await file.OpenReadAsync();
                await using var target = File.Create(destination);
                await source.CopyToAsync(target);

                return PhotoResult.Saved(destination);
            }
            catch (PermissionException)
            {
                return PhotoResult.Failed("Permission denied. Allow camera and photo access in your device settings.");
            }
            catch (FeatureNotSupportedException)
            {
                return PhotoResult.Failed("This device does not support that photo feature.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return PhotoResult.Failed("The photo could not be saved on this device.");
            }
        }
    }
}
