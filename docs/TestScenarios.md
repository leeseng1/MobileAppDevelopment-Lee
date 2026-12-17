# Test Scenarios

Start the API first: `dotnet run --project FitnessTracker.Api --launch-profile http` (auth ON). Workouts are recorded on the **Quick Log** tab and listed on the **Workouts** tab (with photo and sync badge).

## Automated (xUnit)
Run `dotnet test FitnessTracker.Tests` (unit + SQLite integration) and `dotnet test FitnessTracker.Api.Tests` (API integration). All tests should pass. See the developer guide for what each file covers.

## Manual: authentication (kept from Project 4)

| # | Scenario | Steps | Expected result |
| --- | --- | --- | --- |
| A1 | Browse without login | Open the Workouts tab while logged out. | List loads. Status says you are browsing as a guest. |
| A2 | Write needs login | While logged out, tap **Add workout**, or Edit/Delete on a workout. | The login page opens. |
| A3 | Login | Log in as `admin` with the demo password. | Back on the list, status shows the user, button says **Log out**. |
| A4 | Sync needs login | Log out. On Quick Log, save a workout online. | Saved locally, stays *waiting to sync*, status says to log in. Log in, return to Quick Log (or tap **Sync now**): it syncs and appears on the Workouts tab. |

## Manual: final-project features

| # | Scenario | Steps | Expected result |
| --- | --- | --- | --- |
| 1 | Save while online | Logged in, Offline mode OFF. Enter "Running", 30, 250. Swipe to save. | Arrow spins, green check pops in, status says all caught up, card shows *Synced*. Workout appears on the Workouts tab (from the API). |
| 2 | Save while offline | Turn Offline mode ON. Save "Cycling", 45, 400. | Saved immediately. On the Workouts tab it is at the top as *waiting to sync*. Status says it will sync when back online. API does not have it. |
| 3 | Reconnect | With scenario 2 pending, turn Offline mode OFF. | Sync starts by itself: arrow spins, check mark, card changes to *Synced*. |
| 4 | Manual sync | Save offline, turn offline OFF while on another tab, then tap **Sync now**. | Pending workouts are sent. With nothing pending, status says everything is already synced. |
| 5 | Survives restart | Save offline, close the app completely, reopen. | Workout is still listed as pending. It syncs once online. |
| 6 | Server down | Stop the API. Save a workout online. | Saved locally. Status says it could not reach the server. Stays pending. Start the API and tap **Sync now**: it syncs. |
| 7 | Duplicate refused | Save "Running" twice on the same day while online. | Second one shows *Not accepted* with the reason and is not retried. |
| 8 | Validation | Try empty activity, duration 0, duration 2000, calories -5, past reminder. | A clear error for each. Nothing is saved. |
| 9 | Take photo | Tap **Take photo**, accept permission, take a picture, save the workout. | Preview shows before saving. The card shows the photo afterward. |
| 10 | Choose photo | Tap **Choose photo**, pick an image. Tap **Remove**. | Preview appears, then disappears. Nothing is attached. |
| 11 | Permission denied | Deny camera permission, tap **Take photo**. | Message about permission. App does not crash. |
| 12 | Cancel | Open the camera or picker and back out. | No error. Nothing changes. |
| 13 | No camera | Run on a device without a camera (e.g. some desktops or simulators). | *Take photo* is hidden. *Choose photo* still works. |
| 14 | Photo kept offline | Attach a photo, save with Offline mode ON, then sync. | Photo remains on the card after syncing. |
| 15 | Upgrade existing install | Run the new version over an install of the old version. | App starts normally. Old goals are still there. |
| 16 | Workouts tab offline | Stop the API, open the Workouts tab. | Error line says the server cannot be reached and the phone's workouts are listed. |
| 17 | Open an unsynced workout | Tap a *waiting to sync* row on the Workouts tab. | Message explains it can be opened once it reaches the server. No crash. |
| 18 | Diet log page | On Diet, add a food entry, then tap **View diet log**. | "Added ..." confirmation; the log page lists all entries newest first; tapping an entry shows calories and macros. |
| 19 | Goal progress ring | On Goals, add a goal, tap its card, enter a value at or past the target, tap **Update progress**. | Ring fills and turns into a green check mark. |
