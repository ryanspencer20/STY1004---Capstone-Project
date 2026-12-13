# STY1004 Capstone — Downtown Sudbury Traffic Platform

Phase 2 of the STY1004 software-development capstone. The platform is a shared rules engine for a corridor of traffic lights inspired by downtown Sudbury. An external simulator can connect to the API and try signal timings on the fly. The simulator itself is not part of this repository as it out of scope for this project.

Phase 1 (`Phase 1/IoTPlatform`) remains the original domain, application, and persistence work. Phase 2 work happens in `Phase 2/IoTPlatform.Phase2`. The Phase 2 solution already contains a copy of those layers plus the MVC dashboard. New Phase 2 code belongs in that solution, not in new copies of the domain projects.

## Problem

Consecutive downtown signals currently turn red together and break the flow of traffic along the corridor. This platform keeps the timing rules, the count-based override, and the red-light and speeding checks in one place. Camera telemetry is simulated. The municipality context is the Sudbury.com report on uncoordinated corridors [1](#references).

The rules engine combines a time schedule (minimum green, maximum green, yellow, advanced green) with a vehicle-count override. Serial numbers identify the records both clients use: locations are `INT-001` style, cameras are `CAM-001` style. Each serial is 7 characters, starts with `INT-` or `CAM-`, and ends in three digits.

## How the platform will function

Two programs use one API. Neither one copies `SignalRule`, `IntersectionLocation`, or `ViolationAlerts` into its own project.

| Client | Role |
|---|---|
| Dashboard (`IoTPlatform.Web`) | The control screen. People create, read, update, and delete the parameters a simulator will use. |
| External simulator | Out of this repository. It reads the current parameters, posts a vehicle count or a speed, and displays the decision the API returns. |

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

Saving a rule looks up the location first. The location has to exist. Updating a stored rule is only valid for a location and approach that were created already.

Corridor safety stays on the API side. A green or advanced green is refused unless the opposite vehicle approach is red and both pedestrian signals are stopped. Pedestrians move only while both vehicle approaches are red. The simulator does not reimplement those transitions.

Red-light and speeding checks stay in `ViolationAlerts`. The simulator posts the observed signal and speed. A red signal can record a red-light log. A speed above 70 km/h can record a speeding log. Any other case is a successful "nothing recorded" result, not an error. The 70 km/h cutoff is not repeated in the dashboard or in simulator code.

Target HTTP shape:

| Caller | Call | Purpose |
|---|---|---|
| Dashboard | `POST /api/locations`, `GET /api/locations/{serial}` | Create and open an intersection |
| Dashboard | `POST /api/devices`, `GET /api/devices/{serial}` | Register and open a camera |
| Dashboard | `POST /api/signal-rules`, `GET /api/signal-rules`, update, delete | The parameter catalog |
| Simulator | `GET /api/signal-rules?locationSerial=INT-001` | Read the live rule before a run |
| Simulator | `POST /api/telemetry` | Submit a count and a speed |
| Simulator | Decision read | Whether the count overrides, and the next signal state |
| Simulator | `POST /api/violations/red-light`, `POST /api/violations/speeding` | Ask the platform to judge the event |

Swagger on the API project is the contract. The dashboard and any simulator build against that document.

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

The Phase 2 solution builds and the unit tests pass. The pieces below are not in the repository yet: the API project, Swagger, dashboard calls to the API, GitHub Actions, and Docker Compose.

The dashboard at `IoTPlatform.Web` has signal-parameter pages (list, create, details, edit, delete). Those pages still use one hard-coded row and do not save. The page model has a single green duration and allows an advanced green of 0. The live contract is the signal-rule table above. The form changes to match that contract before it is connected.

`Program.cs` in the web project does not register the application classes or the repository. Opening the site does not reach the domain.

From `Phase 2/IoTPlatform.Phase2`:

```bash
dotnet build IoTPlatform.Phase2.slnx
dotnet test IoTPlatform.Phase2.slnx
dotnet run --project IoTPlatform.Web
```

The dashboard listens on `http://localhost:5168` and `https://localhost:7241`. The signal-parameter pages are under the Signal Parameters controller.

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

Owns `IoTPlatform.Api` in the Phase 2 solution: Swagger, request and response models, dependency registration, and the status-code mapping.

- Reference `IoTPlatform.Application` and `IoTPlatform.Infrastructure`. Leave the Phase 1 folder unchanged.
- Register `TrafficLightDataRepository` for the repository interfaces, then register `DeviceActions`, `IntersectionActions`, and `ViolationAlerts`.
- Add application methods where the domain already has the behavior but no method is exposed yet: save and load a location, list signal rules, and return the override and next-state decision.
- Publish Swagger before the dashboard is wired, so the other roles build against the contract rather than against controller code.
- Add API integration tests. One test saves a camera and reads it back. One test posts a signal rule with `advancedGreenSeconds` of 0 and expects 400.
- Write the API section of this README when Swagger is actually reachable: how to run the API project and the Swagger URL.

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
- New application methods added for the API get unit coverage here when they contain branching. API host tests stay with the API role.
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

1. API project with Swagger and dependency registration, then the device and location calls.
2. Signal-rule create and list, with the contract in this README matching Swagger.
3. Dashboard form updated to that contract, then Collin connects the pages.
4. Telemetry, violation, and decision calls for a simulator to use.
5. API integration tests, Alex's workflow, and Zach's Compose file.
6. README run steps updated so a fresh clone matches what the containers actually do.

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
