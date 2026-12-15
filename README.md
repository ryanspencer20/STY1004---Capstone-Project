# STY1004 Capstone — YAFTSA (Yet Another Fun Traffic Systems API)

Phase 2 of the STY1004 software-development capstone. The platform is a shared rules engine for a corridor of traffic lights inspired by downtown Sudbury. An external simulator can connect to the API and try signal timings on the fly. The simulator itself is not part of this repository as it out of scope for this project.

Phase 1 (`Phase 1/IoTPlatform`) remains the original domain, application, and persistence work. Phase 2 work happens in `Phase 2/IoTPlatform.Phase2`. The Phase 2 solution already contains a copy of those layers plus the MVC dashboard. New Phase 2 code belongs in that solution, not in new copies of the domain projects.

## Problem

Consecutive downtown signals currently turn red together and break the flow of traffic along the corridor. This platform keeps the timing rules, the count-based override, and the red-light and speeding checks in one place. Camera telemetry is simulated. The municipality context is the Sudbury.com report on uncoordinated corridors [1](#references).

The rules engine combines a time schedule (minimum green, maximum green, yellow, advanced green) with a vehicle-count override. Serial numbers identify the records both clients use: locations are `INT-001` style, cameras are `CAM-001` style. Each serial is 7 characters, starts with `INT-` or `CAM-`, and ends in three digits.

## How the platform will function

Two programs use one API. Neither one copies `SignalRule`, `IntersectionLocation`, or `ViolationAlerts` into its own project.

| Client                        | Role                                                                                                                                                   |
| ----------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Dashboard (`IoTPlatform.Web`) | The control screen. People create, read, update, and delete the parameters a simulator will use.                                                       |
| External simulator            | Out of scope and out of this repository. It reads the current parameters, posts a vehicle count or a speed, and displays the decision the API returns. |

A change made on the dashboard is what the simulator sees on its next call. No simulator rebuild, and no second copy of the rule files.

1. A person saves a location (`INT-001`) and a camera (`CAM-001`) through the dashboard.
2. They save a signal rule for that location and one approach (`NorthSouth` or `EastWest`).
3. The API validates the rule in the domain and stores it.
4. The simulator requests the current rule for `INT-001` before a run.
5. The simulator posts telemetry: camera serial, approach, vehicle count, and speed.
6. The API decides whether the count meets the live threshold, what the next signal state is, and whether the event is a red-light or speeding violation.
7. The person changes a threshold or a duration on the dashboard. The simulator's next read returns the new values.

Business rules stay in the domain. Application classes (`DeviceActions`, `IntersectionActions`, `ViolationAlerts`) are the methods the API calls. Controllers translate HTTP into those calls and translate domain exceptions into status codes. A bad serial, a duration of 0, a minimum green greater than the maximum, or a threshold below 1 comes back as 400. A missing location or device comes back as 404.

The signal-rule contract, for both the dashboard form and Swagger, is:

| Field | Rule |
|---|---|
| `locationSerial` | An `INT-###` serial that has already been saved |
| `approach` | `NorthSouth` or `EastWest` |
| `minGreenSeconds` | Greater than 0, and not greater than maximum green |
| `maxGreenSeconds` | Greater than 0 |
| `yellowSeconds` | Greater than 0 |
| `advancedGreenSeconds` | Greater than 0 |
| `countOverrideThreshold` | Greater than 0. A count at or above this value can override the phase |
| `isEnabled` | When false, the rule does not override or advance the phase |

Saving a rule looks up the location first. The location has to exist. A second rule for the same location and approach is rejected. Changing a saved rule is `PATCH /api/signal-rules/{location}/{approach}`. Removing one is `DELETE` on that same URL. The location stays.

Corridor safety stays on the API side. A green or advanced green is refused unless the opposite vehicle approach is red and both pedestrian signals are stopped. Pedestrians move only while both vehicle approaches are red. The simulator does not reimplement those transitions.

Red-light and speeding checks stay in `ViolationAlerts`. The simulator posts the observed signal and speed. A red signal can record a red-light log. A speed above 70 km/h can record a speeding log. Any other case is a successful "nothing recorded" result, not an error. The 70 km/h cutoff is not repeated in the dashboard or in simulator code.

The implemented calls, status codes, and example bodies are in [API](#api). Swagger on the running API is the contract the dashboard and any simulator build against.

Persistence stays in `IoTPlatform.Infrastructure`. `TrafficLightDataRepository` is the store behind the API. The database file is SQLite (`telemetry.db`). When the platform runs in Docker, only the API container opens that file, and the file lives on a mounted volume so a restart keeps the parameters.

## How the platform will not function

- This repository will not contain the simulator. A simulator is an HTTP client of the API.
- Simulators will not take a project reference to `IoTPlatform.Domain`, `IoTPlatform.Application`, or `IoTPlatform.Infrastructure`, and they will not copy those files in order to run.
- The dashboard will not decide overrides, signal transitions, or violations. It edits parameters and shows what the API stored.
- API controllers will not repeat domain checks that already live in `SignalRule.Create`, `IntersectionLocation.ChangePhase`, `SerialNumber.Parse`, or `ViolationAlerts`.
- The dashboard will not be the telemetry ingest path. Counts and speeds come from the simulator.
- The platform will not process raw video, train a model, recognize vehicle types, decode a video stream, or drive physical signals.
- Live GPS, emergency-vehicle preemption, and transit priority are out of scope.
- Azure deployment is out of this phase. Containerization stops at Docker Compose on a fresh clone.
- Phase 2 does not replace the Phase 1 projects in place. Phase 1 stays as the original solution. The running platform is the Phase 2 solution.
- `GET /api/telemetry/{id}` is not a supported call yet. Telemetry is stored by camera serial and timestamp, not by a single id string.

## What works today

The Phase 2 solution builds. Ryan's API work is done: `IoTPlatform.Api`, review will be needed to finalize section, serves Swagger and the calls in [API](#api), and those calls were checked by hand in Swagger. Automated HTTP tests are not in the suite yet. The dashboard still uses one hard-coded signal-parameter row and does not call the API yet. GitHub Actions and Docker Compose are not in the repository yet.

From `Phase 2/IoTPlatform.Phase2`:

```bash
dotnet build IoTPlatform.Phase2.slnx
dotnet test IoTPlatform.Phase2.slnx
dotnet run --project IoTPlatform.Api
dotnet run --project IoTPlatform.Web
```

The API listens on `http://localhost:5279`. Swagger is `http://localhost:5279/swagger`. The dashboard listens on `http://localhost:5168` and `https://localhost:7241`.

## API

`IoTPlatform.Api` is the HTTP boundary. Controllers parse serial numbers and return status codes. Domain and application code make the decisions. On startup the API runs the Entity Framework migration, which creates the SQLite tables in `telemetry.db` under the local application data folder.

Create records in this order. A camera can be saved before its intersection, but a signal rule requires the location to exist already. `INT-001` is a poor first location test if `CAM-001` was saved with that serial, because the camera save writes a blank location row and a second insert of the same serial fails the primary key.

| Code | Meaning |
|---|---|
| 200 | A read, a signal-rule update, or a decision succeeded |
| 201 | A record was created |
| 204 | No body. A violation was not stored, or a signal rule was deleted |
| 400 | The domain rejected the value. The response body is the exception message |
| 404 | The location, camera, or rule does not exist. A GET with no message returns the standard problem-details document |
| 409 | A signal rule already exists for that location and approach |

| Method | Path | Success |
|---|---|---|
| POST | `/api/devices` | 201 |
| GET | `/api/devices/{id}` | 200 |
| POST | `/api/locations` | 201 |
| GET | `/api/locations/{id}` | 200 |
| POST | `/api/signal-rules` | 201 |
| GET | `/api/signal-rules/{id}/{approach}` | 200 |
| PATCH | `/api/signal-rules/{id}/{approach}` | 200 |
| DELETE | `/api/signal-rules/{id}/{approach}` | 204 |
| POST | `/api/signal-rules/{id}/{approach}/decision` | 200 |
| POST | `/api/telemetry` | 201 |
| POST | `/api/violations/red-light` | 201 or 204 |
| POST | `/api/violations/speeding` | 201 or 204 |

There is no update or delete for cameras, locations, telemetry, or violations. There is no GET for telemetry. Swagger on the running API shows the same calls, with the summary from each controller.

### Cameras

`POST /api/devices` calls `DeviceActions.ExecuteRegistration`.

```json
{
  "deviceSerial": "CAM-001",
  "locationSerial": "INT-001",
  "name": "Paris and Cedar",
  "facingDirection": "North",
  "firmwareVersion": "1.0.0"
}
```

`facingDirection` is `North`, `South`, `East`, or `West`. A serial must be 7 characters, start with `INT-` or `CAM-`, and end in three digits. An empty name or firmware version is 400. `GET /api/devices/CAM-001` returns the saved camera and its lifecycle status. A new camera is `Commissioned`.

### Locations

`POST /api/locations` calls `IntersectionActions.ExecuteRegisterLocation`.

```json
{
  "locationSerial": "INT-002",
  "name": "Paris and Cedar",
  "latitude": 46.49,
  "longitude": -81.01
}
```

`GET /api/locations/INT-002` returns that intersection. A new location starts with both vehicle approaches on `Red`. That default comes from `IntersectionLocation.Register`.

### Signal rules

`POST /api/signal-rules` calls `SignalRule.Create`, then saves the rule on the location. Every duration must be greater than zero, minimum green cannot exceed maximum green, and the count threshold must be greater than zero. Those failures are 400, and the message is the domain message, such as "All durations must be greater than zero."

```json
{
  "locationSerial": "INT-002",
  "approach": "NorthSouth",
  "minGreenSeconds": 10,
  "maxGreenSeconds": 30,
  "yellowSeconds": 4,
  "advancedGreenSeconds": 5,
  "countOverrideThreshold": 8,
  "isEnabled": true
}
```

`GET /api/signal-rules/INT-002/NorthSouth` returns the saved rule. `approach` is `NorthSouth` or `EastWest`.

`PATCH /api/signal-rules/INT-002/NorthSouth` replaces that rule. The location and approach stay in the URL. The body is the same durations as create, without the serial or approach. `SignalRule.Create` validates the new values, then `Apply` writes them onto the existing row. A missing rule is 404. Create still rejects a second rule for the same approach, so an edit must use PATCH.

```json
{
  "minGreenSeconds": 12,
  "maxGreenSeconds": 40,
  "yellowSeconds": 4,
  "advancedGreenSeconds": 5,
  "countOverrideThreshold": 10,
  "isEnabled": true
}
```

`DELETE /api/signal-rules/INT-002/NorthSouth` removes that approach only. Success is 204 with no body. The location and any rule on the other approach stay. A second delete, or a GET after the delete, is 404.

The dashboard edit form still posts one green duration and allows advanced green of 0. Those fields do not match this body. Dylan's form has to gain minimum green, maximum green, and the count threshold before Collin can send the edit to this call. Advanced green of 0 remains 400.

`POST /api/signal-rules/INT-002/NorthSouth/decision` asks the saved rule two questions. `shouldOverride` comes from `SignalRule.ShouldOverride`. `nextState` comes from `SignalRule.NextState`.

```json
{
  "vehicleCount": 8,
  "currentState": "Green",
  "elapsedSeconds": 30
}
```

For the rule above, a count of 8 returns `"shouldOverride": true` and a count of 7 returns false. Green for 30 seconds returns `"nextState": "Yellow"` because the maximum green is 30. Green for 10 seconds stays `"Green"`. A negative `elapsedSeconds` is 400: "Elapsed time cannot be negative." A disabled rule does not override and does not advance the phase.

### Telemetry

`POST /api/telemetry` calls `TrafficTelemetry.Record` and stores the reading. The camera must already exist.

```json
{
  "deviceSerial": "CAM-001",
  "approach": "NorthSouth",
  "vehicleCount": 8,
  "speedKph": 40
}
```

The response includes `recordedAt` in UTC. A speed of 0 or below is 400: "Speed must be greater than zero." A negative vehicle count is 400. There is no GET by id. The stored key is the camera serial, the timestamp, and the approach.

### Violations

Both calls confirm the camera, then call `ViolationAlerts`. The controller does not repeat the red-signal check or the 70 km/h check. A saved log is 201. A decision of "not a violation" is 204 with no body.

`POST /api/violations/red-light` records a log only when `signal` is `Red`.

```json
{
  "deviceSerial": "CAM-001",
  "signal": "Red",
  "speedKph": 40,
  "plate": "ABCD123"
}
```

The same body with `"signal": "Green"` is 204.

`POST /api/violations/speeding` records a log only when `speedKph` is above 70.

```json
{
  "deviceSerial": "CAM-001",
  "signal": "Green",
  "speedKph": 82,
  "plate": "ABCD123"
}
```

The same body with `"speedKph": 40` is 204. `signal` is `Red`, `Yellow`, `Green`, or `AdvancedGreen`. `plate` may be omitted.

### HTTP tests

Alex develops and runs these tests in `IoTPlatform.UnitTests`. They are not written yet. Each test should start the API and call it over HTTP, the same way Swagger does. Set `IOTPLATFORM_DB_PATH` to a temporary SQLite file so a test run does not write to the `telemetry.db` used by `dotnet run`. The API entry point is `Program`, which the test host can reference.

The results to assert:

| Call | Result |
|---|---|
| POST `/api/devices`, then GET | 201, then 200 with status `Commissioned` |
| POST `/api/devices` with an empty name | 400, "Device name is required." |
| POST `/api/devices` with a serial that is not 7 characters | 400 |
| GET `/api/devices/CAM-000` | 404 |
| POST `/api/locations`, then GET | 201, then 200 with both approaches `Red` |
| POST `/api/locations` with a short serial | 400 |
| GET `/api/locations/INT-000` | 404 |
| POST, GET, decision, PATCH, GET, DELETE, GET, DELETE for one signal rule | 201, 200, 200 (`shouldOverride` true and `nextState` `Yellow` at count 8 and 30 seconds; false and `Green` at count 7 and 10 seconds), 200, 200 with threshold 10 and max green 40, 204, 404, 404 |
| POST a rule with `advancedGreenSeconds` 0 | 400, "All durations must be greater than zero." |
| POST the same approach twice | 201, then 409 |
| POST a rule for `INT-000` | 404 |
| Decision with `elapsedSeconds` -1 | 400, "Elapsed time cannot be negative." |
| Decision on a disabled rule at count 8 and 30 seconds | 200, `shouldOverride` false, `nextState` `Green` |
| POST `/api/telemetry` | 201, and `recordedAt` is UTC |
| POST `/api/telemetry` with speed 0 | 400, "Speed must be greater than zero." |
| POST `/api/telemetry` for `CAM-000` | 404 |
| POST `/api/violations/red-light` with `Green`, then `Red` | 204, then 201 |
| POST `/api/violations/speeding` at 70, then 82 | 204, then 201 |
| POST `/api/violations/red-light` for `CAM-000` | 404 |

### Intersection Locations & Devices (API + Web)

From `Phase 2/IoTPlatform.Phase2`, start `IoTPlatform.Api` in one terminal and `IoTPlatform.Web` in a second terminal:

```bash
dotnet run --project IoTPlatform.Api/IoTPlatform.Api.csproj
```

```bash
dotnet run --project IoTPlatform.Web/IoTPlatform.Web.csproj
```

**API routes (`IoTPlatform.Api`):**
- `/swagger` — Swagger UI for testing endpoints


**Web routes (`IoTPlatform.Web`):**
- `/IntersectionLocations` — live locations list
- `/IntersectionDevices` — live devices list
- `/SignalParameter` - signal parameters list


## Run with Docker

Requires Docker Desktop. From the repository root:

    docker compose up --build

| Service | URL |
|---|---|
| API (Swagger) | http://localhost:8080/swagger |
| Dashboard | http://localhost:8081 |

The API stores `telemetry.db` on the `telemetry-data` volume, so saved locations, devices, and rules survive a restart. Only the API container opens the database.

Stop the platform with `Ctrl+C`, then:

    docker compose down

To start over with an empty database, remove the volume too:

    docker compose down -v

## Team roles

Each person commits under their own GitHub account and should be able to explain the code in their commits.

### Ryan - API integration

Done, needs review and sign off from two team members. Owns `IoTPlatform.Api`: Swagger, the calls in [API](#api), dependency registration, and the status-code mapping. Those calls were checked in Swagger. The dashboard is not wired to these calls yet. HTTP tests are Alex's work, not part of this role.

### Dylan — MVC dashboard

Owns `IoTPlatform.Web` as the control screen.

- Signal-parameter pages collect the signal-rule fields: minimum green, maximum green, yellow, advanced green, count threshold, approach, enabled, and location serial.
- Validation text on the form matches the domain rules so a person sees the same failures Swagger returns as 400.
- List, create, details, edit, and delete stay in this project. The pages do not call the domain projects directly.
- Device and location screens follow the same pattern once the API exposes them.

### Collin — connecting the API and the dashboard

Owns the line between Dylan's pages and the API.

- Replace the hard-coded signal-parameter list with HTTP calls to the API.
- Create, edit, and delete post to the signal-rule endpoints and show the API error when validation fails.
- The dashboard is an HTTP client. It does not open `telemetry.db` and does not reference the Infrastructure project for data access.
- Agree the request bodies with the API role before wiring a page. Swagger is the source of those bodies.

### Alex — unit tests and GitHub Actions

Owns the MSTest suite and the workflow that runs it.

- `IoTPlatform.UnitTests` keeps covering domain rules and application behavior. Phase 1 tests in the Phase 1 folder stay as they are.
- Develop and run the HTTP tests in [HTTP tests](#http-tests) inside this same project. New API behavior gets a test here: a domain or application branch, and an HTTP call when the status code is part of the contract.
- Add a GitHub Actions workflow that runs `dotnet build` and `dotnet test` on `Phase 2/IoTPlatform.Phase2/IoTPlatform.Phase2.slnx`.
- The workflow does not deploy anywhere.

### Zach — containerization

Owns Docker Compose for a fresh clone. Azure is out of this phase.

- `docker compose up --build` builds and starts the API and the dashboard.
- The dashboard reaches the API on the compose network.
- Only the API service opens SQLite. The database file is a mounted volume.
- Document the compose command and the local URLs in this README when the files exist.
- No Azure Container Apps, no cloud URL, and no cloud database in this phase.

## Suggested build order

1. API project with Swagger, devices, locations, signal rules (including update and delete), telemetry, violations, and the decision call. Done. See [API](#api).
2. Dashboard form updated to the signal-rule contract, then Collin connects the pages.
3. Alex's HTTP tests and GitHub Actions workflow, and Zach's Compose file. See [HTTP tests](#http-tests).
4. README run steps updated again when Compose is the way a fresh clone starts.

## Course checklist for this phase

- [ ] `dotnet build` and `dotnet test` pass on the Phase 2 solution.
- [ ] `docker compose up --build` runs the API and the dashboard from a fresh clone.
- [ ] This README explains how to run the platform.
- [ ] Slides are uploaded before the presentation class. Every member presents the code they committed.
- [ ] Technical report PDF (3–5 pages): architecture diagram, design decisions, test summary, and a contributions table with commit links.
- [ ] Every member has commits under their own GitHub account.
- [ ] Azure deployment is intentionally left out.

## References

[1] T. Clarke, "Hate red light waits? Sudbury project optimizing traffic flow," Sudbury.com, Aug. 15, 2023. [Online]. Available: https://www.sudbury.com/local-news/hate-red-light-waits-sudbury-project-optimizing-traffic-flow-7408291
