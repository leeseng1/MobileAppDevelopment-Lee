# Developer Guide

## Solution layout

| Project | Purpose |
| --- | --- |
| `FitnessTracker/` | .NET MAUI app (MVVM, dependency injection). Android, iOS, Mac Catalyst, Windows. |
| `FitnessTracker.Api/` | ASP.NET Core Web API. JWT login, switchable JSON or SQL Server storage (Project 4). |
| `FitnessTracker.Tests/` | Unit tests for the app's logic (sync, API client, login/token handling, validation, SQLite store). |
| `FitnessTracker.Api.Tests/` | Integration tests: the real API started in memory and called over HTTP (auth rules, validation, CRUD). |

## Component structure

```mermaid
flowchart TB
    subgraph Views["Views (XAML, bindings only)"]
        WLP[WorkoutListPage]
        WDP[WorkoutDetailPage]
        WEP[WorkoutEditPage]
        LP[LoginPage]
        QLP["WorkoutLogPage (Quick Log form)"]
        FLP["FoodLogPage (Diet)"]
        DLP[DietLogPage]
        GP[GoalsPage]
    end

    subgraph ViewModels
        WLVM[WorkoutListViewModel]
        WDVM[WorkoutDetailViewModel]
        WEVM[WorkoutEditViewModel]
        LVM[LoginViewModel]
        QLVM[WorkoutLogViewModel]
        FLVM[FoodLogViewModel]
        DLVM[DietLogViewModel]
        GVM["GoalsViewModel + WorkoutGoalCardViewModel"]
    end

    subgraph Services["Services (registered in MauiProgram)"]
        API[WorkoutApiService]
        AUTH[AuthService]
        NAV[ShellNavigationService]
        SYNC[SyncService]
        CLIENT[WorkoutApiClient]
        STORE["WorkoutLocalStore (SQLite)"]
        NET[MauiNetworkStatus]
        PHOTO["PhotoService (MediaPicker)"]
        VAL[WorkoutInputValidator]
    end

    subgraph Http["Shared HttpClient"]
        HANDLER[AuthHeaderHandler]
        TOKENS["SecureTokenStore (SecureStorage)"]
    end

    WLP --> WLVM
    WDP --> WDVM
    WEP --> WEVM
    LP --> LVM
    QLP --> QLVM
    FLP --> FLVM
    DLP --> DLVM
    GP --> GVM

    WLVM & WDVM & WEVM --> API
    WLVM & WDVM & WEVM & LVM --> NAV
    WLVM & WDVM & WEVM & LVM --> AUTH
    WLVM -->|"merged with phone workouts"| STORE
    QLVM --> STORE & SYNC & PHOTO & NET & VAL & NAV
    FLVM --> NAV
    SYNC --> STORE & CLIENT & NET

    API & AUTH & CLIENT --> HANDLER
    HANDLER --> TOKENS
    AUTH --> TOKENS
    HANDLER -->|"Bearer token"| WEBAPI[(FitnessTracker.Api)]
    WEBAPI --> DS{"DataSource setting"}
    DS -->|Json| JSON[(workouts.json)]
    DS -->|SqlServer| SQL[(SQL Server in Docker)]
```

### Screens
- **Workouts tab**: one list with every workout. Workouts saved on the phone that have not reached the server yet (waiting to sync, or not accepted) come first, then the API's workouts, newest first. A synced phone workout is matched to its API copy by `ServerId`, so it appears once and keeps its photo (`WorkoutListMerger`). If the API cannot be reached, the tab shows the phone's workouts instead. Only rows that exist on the server can be opened for edit/delete.
- **Quick Log tab**: the record-a-workout form (photo, offline mode, sync status) in a single scroll; **See all workouts** jumps to the Workouts tab.
- **Diet tab**: today's progress and the add form in a single scroll; **View diet log** opens the Diet Log page (every entry, newest first, tap for details).
- **Goals tab**: diet goals, the add-goal form, and the saved workout goals as cards with the progress ring (fills green, turns into a check mark when reached; tap a card to update progress).

The rules that keep this MVVM:
- Pages only bind to their view model. The code-behind exceptions are animations (sync icon, swipe to save) and the lists' `SelectionChanged`, which forwards the tapped row to a view-model command (see "Bug notes").
- View models get every service through their constructor (DI). They never create `HttpClient`, never open SQLite directly, and never call `Shell` (navigation goes through `INavigationService`, so view models can be tested).
- There is **one** `HttpClient` in the app. Its `AuthHeaderHandler` adds the login token to every request, so the online screens (Project 4) and the offline sync (final project) are authenticated the same way.

## Data flow

### 1. Browsing and editing online (Project 4)

```mermaid
sequenceDiagram
    participant U as User
    participant VM as WorkoutListViewModel / WorkoutEditViewModel
    participant A as WorkoutApiService
    participant H as AuthHeaderHandler
    participant API as FitnessTracker.Api
    participant DB as Json or SQL Server

    U->>VM: open Workouts tab
    VM->>A: GetAllAsync()
    A->>H: GET /api/workouts
    H->>API: (no token needed)
    API->>DB: read
    API-->>VM: 200 list
    U->>VM: tap Add (logged out)
    VM-->>U: navigate to LoginPage
    U->>VM: log in, then save
    VM->>A: CreateAsync(request)
    A->>H: POST /api/workouts
    H->>API: Authorization Bearer token
    API->>DB: insert
    API-->>VM: 201 (or 400 validation / 409 duplicate / 401 expired)
```

### 2. Quick Log: offline-first save and sync (final project)

```mermaid
sequenceDiagram
    participant U as User
    participant VM as WorkoutLogViewModel
    participant S as WorkoutLocalStore (SQLite)
    participant Y as SyncService
    participant C as WorkoutApiClient
    participant API as FitnessTracker.Api

    U->>VM: fill form, optional photo, swipe to save
    VM->>VM: WorkoutInputValidator
    VM->>S: AddAsync (SyncStatus = Pending)
    alt online
        VM->>Y: SyncPendingAsync()
        Y->>S: GetPendingAsync (oldest first)
        loop each pending workout
            Y->>C: CreateWorkoutAsync
            C->>API: POST /api/workouts (token added by AuthHeaderHandler)
            API-->>C: 201 / 400 / 409 / 401 / 5xx / no connection
            C-->>Y: Success, Rejected or Transient
            Y->>S: MarkSynced / MarkRejected (Transient: stop, keep pending)
        end
        VM-->>U: spinner, then check mark
    else offline
        VM-->>U: "Saved offline, will sync later"
    end
    Note over VM,Y: Sync also runs when connectivity returns, when the page opens, and on "Sync now".
```

**Sync rules (`SyncService`)**
1. Only one sync runs at a time (a second call returns "already running").
2. If offline, nothing is sent.
3. Pending workouts are sent oldest first.
4. Outcome per workout:
   - `Success` (201): marked `Synced`, the server id is stored. It then appears on the Workouts tab too.
   - `Rejected` (400 or 409): marked `Rejected` with a reason; never retried.
   - `Transient` (no connection, timeout, 5xx, 401, 403): the run stops and the rest stay `Pending`. A 401 means "not logged in"; the status line says to log in on the Workouts tab and tap **Sync now**.

Photos stay on the device (`AppDataDirectory/workout-photos`); only the workout fields go to the API.

## Authentication in the app
- `AuthService.LoginAsync` calls `POST /api/auth/login` and saves the token, its expiry and the user name in `SecureTokenStore` (SecureStorage; memory-only fallback where SecureStorage is unavailable, e.g. unpackaged Windows).
- `AuthHeaderHandler` adds `Authorization: Bearer <token>` when a non-expired token exists. If the API answers 401 to a request that carried a token, the handler deletes the token, so the next write sends the user to the login page.
- Reads (`GET`) work without a login; the API's `WriteAccess` policy protects `POST`, `PUT` and `DELETE`.

## Data model changes (`WorkoutEntry`, local SQLite)
New stored fields: `ClientId`, `SyncStatus`, `ServerId`, `SyncError`, `SyncedAtUtc`, `PhotoPath`.
Computed (not stored): `HasPhoto`, `IsPending`, `IsSynced`, `IsRejected`, `SyncLabel`.

`EnsureCreated` never alters existing tables, so `DatabaseInitializer` adds any missing columns to an older `WorkoutEntries` table at startup (`ALTER TABLE ... ADD COLUMN`). A fresh install gets the full schema directly.

## Device features and permissions
- `PhotoService` wraps `MediaPicker`. Photos are copied to `AppDataDirectory/workout-photos/<guid>.<ext>`; file names are generated (`PhotoPaths`), never taken from the original file.
- Android: `CAMERA`, `READ_MEDIA_IMAGES`, legacy storage permissions (API 32 and below), the `IMAGE_CAPTURE` query, camera feature marked optional.
- iOS / Mac Catalyst: `NSCameraUsageDescription`, `NSPhotoLibraryUsageDescription`.
- `MauiNetworkStatus` wraps `Connectivity`. Its `SimulateOffline` switch ("Offline mode" on the Quick Log tab) forces offline for demos and testing.

## Configuration
`Services/ApiConfig.cs` holds the API address: port 5272 (the API's `http` launch profile), `10.0.2.2` on the Android emulator. Android allows cleartext HTTP for development (`usesCleartextTraffic`); switch to HTTPS before shipping.

## Tests

| Project / file | Kind | Covers |
| --- | --- | --- |
| `FitnessTracker.Tests/SyncServiceTests` | unit | offline, ordering, rejected vs temporary failures, no double sync, recovery |
| `FitnessTracker.Tests/WorkoutApiClientTests` | unit | request format, status-code mapping, network failures, token sent through the shared handler |
| `FitnessTracker.Tests/ApiClientAndAuthTests` | unit | login stores the token, wrong password, Bearer header on writes, expired token not sent, 401 logs out, validation and duplicate messages, server down |
| `FitnessTracker.Tests/WorkoutInputValidatorTests` | unit | every form rule and its limits |
| `FitnessTracker.Tests/WorkoutLocalStoreTests` | integration (real SQLite, in memory) | persistence, pending list, status updates, offline-then-sync flow |
| `FitnessTracker.Tests/WorkoutListMergerTests` | unit | Workouts tab merge: unsynced first, synced shown once with its photo, rejected kept, offline fallback |
| `FitnessTracker.Tests/ModelAndHelperTests` | unit | sync labels and flags, photo file naming, database upgrade statements |
| `FitnessTracker.Api.Tests/AuthRulesTests` | integration (real API in memory) | GET public, writes without/with forged token refused, wrong password, validation 400, full create-update-delete with a token |

`FitnessTracker.Tests` cannot reference the MAUI project, so it compiles the MAUI-free source files directly (see its `.csproj`). Anything that needs a device (camera, Connectivity, SecureStorage, Shell) sits behind an interface and is replaced by a fake.

Run everything: `dotnet test FitnessTracker.Tests` and `dotnet test FitnessTracker.Api.Tests` (or Test Explorer). The API tests need no Docker: they use the Json data source and set their own test key and password through environment variables.

## Bug notes
- **Android crash after login (fixed).** The workout rows used a `RelativeSource AncestorType` binding to reach the page's `OpenCommand`. On Android the ancestor lookup returned null when the list filled after login, and the compiled binding threw `NullReferenceException` in generated code. Found from the stack trace pointing at the generated binding getter. Fixed by using the `CollectionView`'s `SelectionChanged` to forward the tapped item to the view model's `OpenCommand`.
- **Port mismatch.** Plain `dotnet run` uses the `https` profile (ports 7100/5100). The app and Postman expect the `http` profile on 5272. Always start the API with `--launch-profile http`.
