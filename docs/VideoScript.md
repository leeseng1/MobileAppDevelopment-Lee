# Video Outline (5 to 8 minutes)

Before recording: `docker compose up -d --wait`, start the API with `dotnet run --project FitnessTracker.Api --launch-profile http`, have a few workouts saved, and log out of the app. Use the Android emulator for the camera.

| Time | Show | Say |
| --- | --- | --- |
| 0:00-0:40 | The app's Workouts tab, then the Quick Log tab | What the app is: Project 4 (secure API + MVVM client) extended with two features: workout photos and offline-first sync. |
| 0:40-1:20 | `docs/DeveloperGuide.md` component diagram | Views bind to view models; services come in through DI (`MauiProgram.cs`); one HttpClient whose `AuthHeaderHandler` adds the login token. |
| 1:20-1:50 | Workouts tab logged out: tap Add, get the login page; log in | Authentication is kept: reads are public, writes need a JWT. |
| 1:50-2:50 | Quick Log: take a photo, preview, save | Camera/library through `MediaPicker`; the file is copied into the app's data folder; permission, cancel and no-camera handling. Arrow spins, check mark, card shows *Synced*. |
| 2:50-3:50 | Turn **Offline mode** ON, save two workouts | They save instantly to SQLite; the Workouts tab shows them at the top as *waiting to sync*. |
| 3:50-4:40 | Turn Offline mode OFF, then open the Workouts tab | Sync starts by itself and the rows change to *Synced* (now served by the API, so they went into SQL Server), keeping their photos. |
| 4:40-5:00 | Save a duplicate for the same day | The API answers 409; the card shows *Not accepted* and it is not retried. |
| 5:00-6:20 | Code: `SyncService.cs`, then `WorkoutLogViewModel.SaveWorkoutAsync`, then `WorkoutApiClient` | Save locally first, then sync; one sync at a time; temporary failures (including 401) stay pending; rejected ones are not retried; the client never touches the token. |
| 6:20-7:20 | Test Explorer: run both test projects | Unit tests (sync, API client, login/token, validation) and integration tests (SQLite store; the real API in memory checking the auth rules). All green. |
| 7:20-8:00 | Wrap-up | Limitations (one-way sync, photos stay on the device), the Android binding bug and how it was found, and the AI Use Note: what I checked and changed myself. |

Tips: zoom the code, use a readable window, and say what each file does in one sentence. Be ready to explain every file you show.
