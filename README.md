# Fitness Tracker: Secure API + MVVM MAUI Client

Semester project (Project 4). The Fitness Tracker app talks to a secure ASP.NET Core API. The API stores workouts in a **JSON file or a SQL Server container**, chosen by one setting, and **JWT login guards every write** (POST, PUT, DELETE). Reading (GET) stays public.

```
MAUI app (MVVM)  --HTTP + Bearer token-->  FitnessTracker.Api  --IWorkoutRepository-->  JSON file
                                                                                     \->  SQL Server (Docker)
```

The app never opens a database connection. Everything it saves goes through the API.

## Contents
- [Setup (secrets)](#setup-secrets)
- [Run the API with the JSON data source](#run-the-api-with-the-json-data-source)
- [Run the API with SQL Server in Docker](#run-the-api-with-sql-server-in-docker)
- [Authentication on and off](#authentication-on-and-off)
- [Postman collection](#postman-collection)
- [The MAUI app](#the-maui-app)
- [Endpoints](#endpoints)
- [Logging](#logging)
- [Security notes](#security-notes)
- [Troubleshooting](#troubleshooting)

## Requirements
.NET 10 SDK, Docker Desktop, Postman, Visual Studio with the .NET MAUI workload (for the app).
Install the EF Core tool once: `dotnet tool install --global dotnet-ef`

## Setup (secrets)
No password, signing key or connection string is stored in Git. They live in **User Secrets** (API) and **.env** (Docker).

1. **Docker password.** Copy `.env.example` to `.env` and pick a SQL Server `sa` password (8+ characters with upper case, lower case, a digit and a symbol).
2. **API secrets** (run from the repository root; use your own values):

   ```powershell
   # Signing key for tokens: any random text of 32+ characters. This generates one:
   $bytes = New-Object byte[] 48; [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
   $key = [Convert]::ToBase64String($bytes)
   dotnet user-secrets set "Jwt:Key" $key --project FitnessTracker.Api

   # Password of the demo login user (the user name is "admin", set in appsettings.json):
   dotnet user-secrets set "Auth:Password" "<choose a demo password>" --project FitnessTracker.Api

   # SQL connection string (same sa password as in .env). Only needed for DataSource = SqlServer:
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=FitnessTracker;User Id=sa;Password=<your .env SA_PASSWORD>;TrustServerCertificate=True" --project FitnessTracker.Api
   ```

If a secret is missing, the API stops at startup and says which one.

## Run the API with the JSON data source
`appsettings.json` has `"DataSource": "Json"` (the default). Data is saved in `FitnessTracker.Api/Data/workouts.json`.

```powershell
dotnet run --project FitnessTracker.Api --launch-profile http
```
The API listens on `http://localhost:5272`. Open `http://localhost:5272/openapi/v1.json` to see the OpenAPI document.

## Run the API with SQL Server in Docker
1. Start the database and wait for it to become healthy:
   ```powershell
   docker compose up -d --wait
   docker compose ps          # STATUS should say "healthy"
   ```
2. Create the schema once (EF Core migration), then commit the new `FitnessTracker.Api/Migrations` folder:
   ```powershell
   dotnet ef migrations add InitialCreate --project FitnessTracker.Api
   ```
   (If the folder already exists in the repository, skip this step.)
3. Change the data source in `FitnessTracker.Api/appsettings.json` to `"DataSource": "SqlServer"` and run the API again. On startup it applies the migration (retrying while the container warms up), so the table is created automatically.

   You can also switch without editing the file: `dotnet run --project FitnessTracker.Api --launch-profile http -- --DataSource=SqlServer`

Stop the database with `docker compose down` (data is kept in the `sqldata` volume; `docker compose down -v` deletes it).

## Authentication on and off
`appsettings.json` has `"Auth": { "Enabled": true }`.

| Setting | POST / PUT / DELETE | GET |
| --- | --- | --- |
| `Enabled: true` | require `Authorization: Bearer <token>`, otherwise **401** | public |
| `Enabled: false` | open (used to test the API alone) | public |

Switch without editing the file: `dotnet run --project FitnessTracker.Api --launch-profile http -- --Auth:Enabled=false`

Get a token with `POST /api/auth/login` and body `{ "username": "admin", "password": "<your demo password>" }`. A wrong password returns **401**. Tokens last 60 minutes.

## Postman collection
File: `postman/FitnessTracker.Api - Project 4 Auth.postman_collection.json` (16 requests).

1. Import it into Postman.
2. Open the collection's **Variables** tab. Set the **current value** of `password` to your demo password (do not use the initial value, and do not commit it).
3. **Auth off:** start the API with `-- --Auth:Enabled=false`, set `authOn` to `false`, run the collection in the Runner. All tests pass.
4. **Auth on:** restart the API normally, set `authOn` to `true`, run again. All tests pass.

The collection checks: login (valid and wrong password), public GETs, writes without a token and with a bad token (401 when auth is on), writes with a token, a validation error (400), a duplicate (409), delete, and cleanup.
Repeat both runs with `DataSource` set to `SqlServer` to show the same endpoints working on SQL.

## The MAUI app
The **Workouts** tab is the API client (the **Quick Log** tab is the older local-only screen from earlier in the semester).

1. Start the API (`dotnet run --project FitnessTracker.Api --launch-profile http`).
2. Run the `FitnessTracker` project from Visual Studio (Windows or an Android emulator). The app finds the API at `http://localhost:5272` (Android emulator: `http://10.0.2.2:5272`); see `FitnessTracker/Services/ApiConfig.cs`.

| What you do | What happens |
| --- | --- |
| Open the Workouts tab | The list loads from `GET /api/workouts`. No login needed. Pull down to refresh. |
| Tap **Add workout** (or Edit or Delete) while logged out | The app opens the **login page**. |
| Log in (user `admin`, your demo password) | The token is stored in SecureStorage and sent as `Authorization: Bearer ...` on every request. |
| Add, edit or delete a workout | `POST`, `PUT` or `DELETE` through the API. With `DataSource = SqlServer` the row is saved in the SQL Server container. |
| Save invalid data (for example duration 0) | The API answers 400 and the app shows its message on the form. |
| Token expires (or the API answers 401) | The token is removed and the app sends you to the login page. |
| API is not running | The list shows "Cannot reach the server. Is the API running?" |

How it is organized (MVVM):
- **Views** (`Views/`): `WorkoutListPage`, `WorkoutDetailPage`, `WorkoutEditPage`, `LoginPage`. XAML only binds to view models.
- **ViewModels** (`ViewModels/`): `WorkoutListViewModel`, `WorkoutDetailViewModel`, `WorkoutEditViewModel`, `LoginViewModel`. They hold state and commands and know nothing about HTTP or pages.
- **Services** (`Services/Api`, `Services/Auth`): `WorkoutApiService` makes the HTTP calls and turns failures into an `ApiResult`; `AuthService` logs in; `AuthHeaderHandler` adds the Bearer header to every request; `SecureTokenStore` keeps the token in SecureStorage (memory-only fallback where SecureStorage is unavailable).
- The app has no SQL code and no database connection. Everything goes through the API.

## Endpoints

| Method | URL | Auth | Success | Failure |
| --- | --- | --- | --- | --- |
| POST | /api/auth/login | public | 200 + token | 400, 401 |
| GET | /api/workouts | public | 200 (optional `?type=` filter) | none |
| GET | /api/workouts/{id} | public | 200 | 404 |
| POST | /api/workouts | **token** | 201 (Location header) | 400, 401, 409 |
| PUT | /api/workouts/{id} | **token** | 200 | 400, 401, 404, 409 |
| DELETE | /api/workouts/{id} | **token** | 204 | 401, 404 |

A duplicate is the same activity type on the same day (409).

## Logging
On startup the API logs the active data source and the authentication state:
```
info: FitnessTracker.Api[0]  Data source: SqlServer
info: FitnessTracker.Api[0]  Authentication: ON (POST, PUT and DELETE require a valid JWT; GET is public)
info: FitnessTracker.Api[0]  Database is up to date (migrations applied).
```
Every create, update and delete is logged with the workout id and the user (`anonymous` when auth is off). Failed logins log only the user name. Passwords, tokens, the signing key and the connection string are never logged.

## Security notes
- Secrets are never committed: `.env` and User Secrets only (`.env` is in `.gitignore`).
- Tokens are signed (HS256) and checked for signature, issuer, audience and expiry.
- The login check compares hashes in constant time.
- All SQL goes through Entity Framework Core, which parameterizes every query.
- Development uses plain HTTP on localhost. Use HTTPS before putting this anywhere real.
- Not included: lockout or rate limiting on login, refresh tokens, multiple users or roles.

## Troubleshooting
| Symptom | Cause / fix |
| --- | --- |
| API stops with "Jwt:Key is missing" or "Auth:Password is not set" | Run the `dotnet user-secrets set` commands above. |
| "DataSource is SqlServer but ConnectionStrings:DefaultConnection is not set" | Set the connection string secret. |
| Logs show "Database is not ready (attempt ...)" | The container is still starting; the API retries for about 30 seconds. Check `docker compose ps`. |
| Login works but writes return 401 | Token expired, or the API was restarted with a different `Jwt:Key`. Log in again. |
| `docker compose` complains `SA_PASSWORD` is not set | Create `.env` from `.env.example`. |
| SQL login fails | The password in the connection string secret must match `.env`. If you changed `.env` after the first start, run `docker compose down -v` once. |

---

# Final Project: Photo Workouts and Offline-First Sync (MAUI app)

This extends the Project 4 app (secure API + MVVM MAUI client) with two features. It keeps the same MVVM structure, dependency injection and JWT authentication.

## New features (record on Quick Log, view on Workouts)

### 1. Workout photos (device hardware: camera and photo library)
- **Take photo** opens the camera and **Choose photo** opens the photo library (MAUI `MediaPicker`).
- The picture is copied into the app's own data folder, previewed before saving, and shown on the workout card.
- Handles: user cancels, permission denied, no camera on the device (the *Take photo* button is hidden and the library still works), and file errors. Each shows a clear message instead of crashing.
- Permissions are declared for Android (`AndroidManifest.xml`) and iOS/Mac Catalyst (`Info.plist`).

### 2. Offline-first save with sync (local storage + animation)
- **Saving always writes to the on-device SQLite database first**, so nothing is lost without a connection.
- `SyncService` sends pending workouts to `POST /api/workouts` when the device is online: right after saving, when connectivity returns, when the page opens, or when **Sync now** is tapped. Synced workouts then appear on the Workouts tab.
- The **Workouts** tab lists every workout in one list (API workouts plus phone workouts not synced yet), with photos and a state: *waiting to sync*, *Synced*, or *Not accepted* (the API refused it, for example a duplicate for that day). Refused workouts are not retried.
- **Animation:** a sync arrow spins while sending, then a green check mark pops in and fades out.
- **Offline mode (demo)** switch: the app behaves as if the network were down, so the offline flow can be shown without changing Wi-Fi settings.

### Layout changes
- Each page has one scrolling area. Quick Log is now just the form; saved workouts are on the Workouts tab.
- The Diet tab has a **View diet log** button that opens a page with every food entry.
- Workout goals and their progress ring (green circle that turns into a check mark) are on the Goals tab.

## Authentication
The sync uses the app's one `HttpClient`, so `AuthHeaderHandler` adds the login token exactly as it does for the Workouts screens. If you are logged out (or the token expired), the API answers 401, the workouts stay pending, and the status line asks you to log in on the Workouts tab and tap **Sync now**.

## Run it
1. Start the database and API as described above (`docker compose up -d --wait`, then `dotnet run --project FitnessTracker.Api --launch-profile http`).
2. Run the app from Visual Studio. Use the Android emulator to try the camera (the emulator reaches the API at `10.0.2.2`; see `Services/ApiConfig.cs`).
3. Tests:
   - `dotnet test FitnessTracker.Tests`: unit tests plus SQLite integration tests.
   - `dotnet test FitnessTracker.Api.Tests`: integration tests that start the real API in memory and check the auth rules over HTTP. No Docker or secrets needed.

## Documentation
- [Developer guide](docs/DeveloperGuide.md): component structure, data-flow diagrams, how sync and login fit together, tests
- [Test scenarios](docs/TestScenarios.md): manual test cases
- [Proposal](docs/Proposal.md)
- [Video outline](docs/VideoScript.md)

## Known limitations
- Sync is one-way (device to server). Workouts created on the Workouts tab are not copied into the Quick Log's local list.
- Photos stay on the device; only the workout fields are sent to the API.
- One demo user; no refresh tokens.

## AI Use Note
AI assistance (Claude, by Anthropic) was used to help design and write the photo feature, the offline-first sync service, the tests, and these documents, and to help debug the Android binding crash.
[STUDENT: add one or two sentences in your own words: what you reviewed, ran, and changed or fixed yourself.]
