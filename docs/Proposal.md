# Final Project Proposal

**Project:** Option 1, extend the Fitness Tracker app.

## Feature 1: Workout photos (device hardware)
Attach a picture to a workout using the camera or the photo library. The picture is stored on the device and shown in the workout list. Handles permission denial, cancellation, and devices without a camera.

## Feature 2: Offline-first save and sync (local storage + animation)
Workouts are always saved to local SQLite first and synced to the existing workout API when the device is online. Each workout shows its sync state, and an animation shows syncing progress and completion. A demo switch simulates being offline.

## Authorization
The features keep the Project 4 architecture: MVVM, dependency injection, and JWT login. The sync uses the same authenticated HttpClient as the rest of the app (the token is added by `AuthHeaderHandler`), so synced workouts are protected by the API's write policy. A missing or expired login keeps the workout pending until the user logs in again.

## Testing and deliverables
Unit tests (sync logic, API client, login/token handling, validation) and integration tests (SQLite store, and the API's auth rules over HTTP), demonstrated in the video; architecture docs with a component diagram and data-flow diagrams (demonstrated in the video); developer documentation; manual test scenarios; GitHub repository with README and AI Use Note; 5 to 8 minute video.
