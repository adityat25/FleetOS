# FleetOS project overview

FleetOS combines an Angular 21 web client, a .NET 10 ASP.NET Core API, and a Hangfire worker. The API and worker use EF Core for SQL Server persistence. [Database design](DATABASE_DESIGN.md) · [Web setup](../src/FleetOS.Web/README.md)

## SDK setup

The solution requires .NET SDK 10.0.404 or a later stable 10.0 SDK. Check the SDK selected from the repository root with `dotnet --version`. [Microsoft .NET 10 SDK downloads](https://dotnet.microsoft.com/download/dotnet/10.0)

If you installed the SDK in the Windows user directory, select it for your PowerShell session before running the commands in this guide.

```powershell
$env:Path = "$env:LOCALAPPDATA\Microsoft\dotnet;$env:Path"
dotnet --version
```

## Implemented modules

| Module | Current functionality |
| --- | --- |
| Fleet and driver records | Trucks, vans, pickups, cars, buses, trailers, containers, driver assignments, documents, and odometer readings |
| Customers and routes | Customer profiles and reusable routes for trip planning |
| Trip operations | Trip planning, powered vehicle assignment, trailer and container attachments, dispatch, completion, cancellation, advances, fuel entries, and expenses |
| Maintenance | Vehicle service history and breakdown tracking, with scheduled maintenance predictions |
| Billing and financing | Invoices for completed trips, customer payments, payment allocations, vehicle loans, and EMI installment tracking |
| Dashboard and analytics | Fleet and driver status, recent trips, fuel consumption and cost, operational KPIs, trip profitability, and monthly financial reports |
| Background jobs | Daily fuel analytics, driver scores, and maintenance predictions, plus weekly expense forecasts |
| Staff access | Invite-only accounts, JWT access and rotating refresh cookies, password setup and recovery, role policies, and audit stamping on fleet records |
| AI Copilot | Permission-controlled chat through a configured OpenAI-compatible provider. An embedding and Qdrant retrieval service is also available in the AI project |

## Application architecture

```mermaid
flowchart TB
    Client["FleetOS.Web Angular client"] -->|Same-origin HTTPS, JWT, and session cookies| API["FleetOS.API"]
    API -->|Fleet requests| Services["Fleet services"]
    Services --> Persistence["Repositories and FleetDbContext"]
    Persistence --> FleetSql[("FleetOSDb")]
    API -->|Staff accounts and sign-in| Identity["Identity and FleetIdentityDbContext"]
    Identity -->|auth schema| FleetSql
    API -->|Admin chat| Chat["FleetOS.AI chat client"]
    Chat --> Provider["Configured chat provider"]
    API -->|Admin dashboard| JobsSql[("FleetOSJobsDb")]
    Worker["FleetOS.BackgroundJobs"] -->|Scheduled execution| JobsSql
    Worker -->|Reads fleet data and writes results| Persistence
```

Services depend on repository interfaces and a scoped unit of work. EF Core implementations use the same fleet context for related changes in a request or job. The chat handler sends prompts directly to the configured chat provider. Vector operations initialize the `fleet-copilot` collection on demand through the Qdrant gRPC endpoint, which defaults to `localhost:6334`.

| Project | Responsibility |
| --- | --- |
| `FleetOS.Web` | Dashboard, fleet and billing forms, reports, staff administration, and Copilot. The Angular development server proxies API requests to ASP.NET Core. The API can serve the published Angular build from `wwwroot`. |
| `FleetOS.API` | HTTP routes, cookie and CSRF handling, authorization policies, staff audit stamping, and the admin Hangfire dashboard |
| `FleetOS.Application` | Service and repository interfaces, DTOs, pagination models, and mappings |
| `FleetOS.Domain` | Fleet entities, enums, and domain rules for creation and updates |
| `FleetOS.Infrastructure` | Service and repository implementations, EF Core contexts, migrations, and Identity account storage |
| `FleetOS.BackgroundJobs` | Hangfire worker and scheduled analytics and forecasting services |
| `FleetOS.AI` | Chat, embedding, and Qdrant clients and services |
| `FleetOS.API.Tests` | SQL Server integration tests for staff accounts, authorization, session rotation and expiry, and mixed-fleet operations |

## Background jobs setup

Both the API's `/hangfire/` dashboard and `FleetOS.BackgroundJobs` use `ConnectionStrings:HangfireConnection`, which defaults to `FleetOSJobsDb` on `localhost`. The worker uses `ConnectionStrings:DefaultConnection` to read fleet data and save scheduled analytics in `FleetOSDb`. [Scheduled analytics tables](DATABASE_DESIGN.md#scheduled-analytics-and-forecasts)

Create the empty jobs database before starting either process. Hangfire installs and updates its `HangFire` schema using the configured SQL login. The Fleet and Identity EF migrations apply to `FleetOSDb`.

```powershell
sqlcmd -S localhost -d master -E -C -b -Q "IF DB_ID(N'FleetOSJobsDb') IS NULL CREATE DATABASE [FleetOSJobsDb];"
dotnet run --project src/FleetOS.BackgroundJobs
```

For deployment, set `ConnectionStrings__HangfireConnection` in both processes to point to the same jobs database. When switching from the old shared database, finish pending work on the old store and stop its worker before switching both connections. The worker registers its recurring schedules in the new store on startup. Existing job history and queued records stay in the old database.

## Staff authentication

FleetOS uses ASP.NET Core Identity for staff accounts. Angular keeps short-lived JWT access tokens in memory and sends them as `Authorization: Bearer <accessToken>` to the same-origin API. The browser stores the rotating refresh token in a secure, HTTP-only, same-site cookie. Staff accounts have one of five roles and use GUIDs for user and role IDs.

| Policy | Default roles | Access |
| --- | --- | --- |
| `Staff.Admin` | Super Admin, Admin | Manage staff accounts and role permissions |
| `Operations.Read` | Super Admin, Admin, Operations, Viewer | Read fleet and dispatch records, operational dashboard data, and operational reports |
| `Operations.Write` | Super Admin, Admin, Operations | Manage vehicles, drivers, assignments, routes, customers, trips, fuel, and maintenance records |
| `Operations.Costs` | Super Admin, Admin, Operations, Finance | Include fields marked `OperationalCost` in shared API responses |
| `Billing.Manage` | Super Admin, Admin, Finance | Manage invoices, payments, allocations, trip expenses, vehicle loans, and installments. Read financial reports and billing lookup lists |
| `Maintenance.Predictions` | Super Admin, Admin | View saved maintenance predictions on the overview |
| `Copilot.Use` | Super Admin, Admin | Open Fleet Copilot and send questions |
| `Jobs.Manage` | Super Admin, Admin | Open Hangfire and manage background jobs |

Open **Administration > Role access** as Admin or Super Admin to manage permissions for Admin, Operations, Finance, and Viewer. Changes apply to everyone assigned to the role. The API enforces saved changes on the next authorized request. Angular picks up the revised permissions when the session refreshes or the page reloads. The overview stays available to signed-in staff and shows the sections they can use. [Authorization policies](../src/FleetOS.API/Authentication/WebAuthenticationExtensions.cs)

Super Admin always has every permission. Admin and Super Admin always have `Staff.Admin`, so changes to module access preserve access to the role editor. Only a Super Admin can assign the Super Admin role, edit a Super Admin account, or issue its password setup code. The API protects the last enabled Super Admin from being disabled or demoted.

### First administrator

Set `ConnectionStrings:DefaultConnection` and provide `Auth:BootstrapAdmin:Email` and `Auth:BootstrapAdmin:Password` through user secrets for local development or your deployment's secret configuration. The password must be 12–128 characters and meet Identity's password rules.

```powershell
dotnet dev-certs https --trust
dotnet run --project src/FleetOS.API -- --bootstrap-admin
dotnet run --project src/FleetOS.API --launch-profile https
```

The bootstrap command applies the Identity migrations and creates the first administrator only. Clear the bootstrap password from your secret configuration after the account is created. The Development profile applies both SQL Server migration sets at startup. For a deployed environment, apply `FleetDbContext` and `FleetIdentityDbContext` migrations before starting the API.

#### First Super Admin

Set `Auth__BootstrapSuperAdmin__Email` and `Auth__BootstrapSuperAdmin__Password` through the deployment's secret configuration or the corresponding `Auth:BootstrapSuperAdmin` settings in local user secrets. Use a separate staff email and a password that satisfies the same Identity rules. Run the command from the solution root.

```powershell
dotnet run --project src/FleetOS.API --launch-profile https -- --bootstrap-super-admin
```

The command applies the Identity migrations and creates the first Super Admin. Clear the bootstrap password afterwards. Apply `AddSuperAdminAndRoleAccess` before starting the updated API in production. The migration adds the role and seeds existing roles with their previous access. [Role and permission tables](DATABASE_DESIGN.md#staff-accounts-roles-and-sessions)

#### Local development seed

Run this command from the solution root to seed the local development database.

```powershell
dotnet run --project src/FleetOS.API --launch-profile https -- --seed-dev-admin
```

Sign in with username `test` and password `password`. The seed applies the Identity migrations and creates the development Super Admin with a hashed password. When the original seeded `admin` account exists, it changes that account to `test` and Super Admin in place, preserving its ID, email, and password and invalidating prior sessions. The seeded account can sign in only in Development.

### Session settings

Set these options under `Auth:Session` in the API configuration. Use environment variable names like `Auth__Session__RefreshUrl` to override a deployment.

| Setting | Default | Behavior |
| --- | --- | --- |
| `RefreshUrl` | `/api/auth/refresh` | POST route for rotation. Use an unused lowercase path under `/api/auth/`. Angular discovers it from the CSRF response. |
| `AccessTokenLifetime` | `00:10:00` | Lifetime of one JWT, capped by the overall session deadline. |
| `IdleTimeout` | `00:30:00` | Time allowed without activity. |
| `AbsoluteTimeout` | `08:00:00` | Maximum elapsed time from sign-in. |
| `ExtendOnActivity` | `true` | Protected API requests and refreshes restart the inactivity timeout. Angular also requests a throttled refresh on clicks and typing in the active tab. Set to `false` for a fixed timeout from sign-in. |
| `Issuer` | `FleetOS` | JWT issuer. |
| `Audience` | `FleetOS.API` | JWT audience. |
| `SigningKey` | Deployment secret | Base64-encoded cryptographically random key of at least 32 bytes. Development creates an ephemeral key when this setting is empty. |

Apply the `AddStaffSessions` Identity migration and set `Auth__Session__SigningKey` before deploying. API replicas for the same deployment share the signing key and ASP.NET Core Data Protection key ring. Keep the signing key in the deployment's secret store.

### Browser requests

1. Request `GET /api/auth/csrf` over HTTPS. Keep the response cookie and send the returned `token` in the `X-CSRF-TOKEN` header for login, refresh, password setup, and logout. Cookie-authenticated API writes also require the header.
2. Send `POST /api/auth/login` with `password` and either `email` or `username`. A successful response is `200 OK` with `accessToken`, `expiresAt`, `sessionId`, `activityRefreshAfterSeconds`, and `permissions`. Sign-in sets both the refresh cookie and an Identity application cookie used for browser access to Hangfire. Use `GET /api/auth/me` with the bearer token to read the current GUID, role, and permissions.
3. To renew, fetch a fresh CSRF token and POST to the returned `refreshUrl` with cookies enabled. Send the current `sessionId` to keep renewal tied to the same login. On page reload the browser cookie can restore the session. Reusing a rotated refresh token revokes the session. `POST /api/auth/logout` revokes its tokens and clears the cookies.
4. As Admin, use `GET /api/staff/roles` to obtain role GUIDs. Send `POST /api/staff/invitations` with `email` and `roleId`. Give the returned `userId` and one-time `token` to the intended staff member through a private channel. They send both values and their chosen `password` to `POST /api/auth/set-password`.
5. Use `PUT /api/staff/{id}` with `roleId` and `isEnabled` to manage access. `POST /api/staff/{id}/password-setup` issues a fresh one-time token for an enabled account. Password setup tokens expire after 24 hours. Role changes, disabling an account, and password resets invalidate the affected sessions.

Users with `Jobs.Manage` can open `/hangfire/` from the overview. [Background jobs setup](#background-jobs-setup)

## Mixed fleet

Use `/api/vehicles` for the vehicle register. The register supports server-side search by vehicle number, registration, make, or model and filters for `vehicleType`, `towable`, `available`, and `usesFuel`. Vehicle documents, loans, breakdowns, and odometer records use `vehicleId`. Finance can select any vehicle type through `/api/billing-lookups/vehicles`.

A new trip selects one powered vehicle and can include trailer and container IDs in `attachedVehicleIds`. A planned trip's attachments can be edited. Send an empty array to clear them, or omit the field to preserve them on an update. Starting a trip checks availability for the driver and each selected vehicle. Completing or cancelling an active trip releases the selected vehicles. Cargo weight and unit can be supplied together when relevant. Diesel, petrol, CNG, and LNG vehicles use the recorded fuel-volume workflow. Electric trips can record distance and travel time.

## API data flow

The Angular client sends requests to ASP.NET Core controllers. Fleet controllers typically call an application service, which validates the request and uses repositories backed by `FleetDbContext`. The service saves related changes through the scoped unit of work. Read endpoints return DTOs or report aggregates. The tables below list the physical SQL Server names used in those operations. [Database relationships](DATABASE_DESIGN.md)

### Staff and sessions

Bearer tokens and session-backed Identity cookies are checked against `auth.StaffSessions` and `auth.AspNetUsers`. Standard role permissions are loaded from `auth.StaffRoleAccess` for authorization. With activity extension enabled, authenticated requests to protected endpoints can update the idle deadline. The fleet, reporting, and Copilot tables below show the data accessed by each handler.

| Endpoint | What it does | Reads | Writes |
| --- | --- | --- | --- |
| `GET /api/auth/csrf` | Returns an antiforgery token and the configured refresh URL. Sets the antiforgery cookie. | — | — |
| `POST /api/auth/login` | Checks credentials and account status, starts a staff session, and returns a JWT, session cookies, and current permissions. | `auth.AspNetUsers`, `auth.AspNetUserRoles`, `auth.AspNetRoles`, `auth.AspNetUserClaims`, `auth.AspNetRoleClaims`, `auth.StaffSessions`, `auth.StaffRoleAccess` | `auth.AspNetUsers` for lockout counters when needed. `auth.StaffSessions` for the new session and session cleanup. |
| `POST /api/auth/refresh` by default | Uses the refresh cookie to renew the JWT, return current permissions, and rotate the refresh token. Reuse of a rotated token revokes the active session. | `auth.StaffSessions`, `auth.AspNetUsers`, `auth.AspNetUserRoles`, `auth.AspNetRoles`, `auth.StaffRoleAccess` | `auth.StaffSessions` for the new hash, updated idle deadline when enabled, or replay revocation. |
| `GET /api/auth/me` | Returns the signed-in staff ID, email, role, and permissions. | `auth.AspNetUsers`, `auth.AspNetUserRoles`, `auth.AspNetRoles`, `auth.StaffRoleAccess` | — |
| `POST /api/auth/set-password` | Redeems a setup or recovery token, confirms the email, and resets password and lockout state. | `auth.AspNetUsers` | `auth.AspNetUsers` including the password hash and security stamp. |
| `POST /api/auth/logout` | Revokes the current session and clears authentication cookies. | — | `auth.StaffSessions` deletes the matching row when a session ID is available. |
| `GET /api/staff` | Lists staff accounts with their role and enabled and confirmation status. | `auth.AspNetUsers`, `auth.AspNetUserRoles`, `auth.AspNetRoles` | — |
| `GET /api/staff/roles` | Lists the role IDs and names the caller can assign in the staff form. | `auth.AspNetRoles` | — |
| `POST /api/staff/invitations` | Creates an unconfirmed staff account, assigns a role, and returns a password setup token. | `auth.AspNetRoles`, `auth.AspNetUsers` | `auth.AspNetUsers`, `auth.AspNetUserRoles` |
| `PUT /api/staff/{id}` | Updates the role or enabled state. A security stamp change invalidates existing sessions. | `auth.AspNetUsers`, `auth.AspNetUserRoles`, `auth.AspNetRoles` | `auth.AspNetUsers` and `auth.AspNetUserRoles` when the role changes. |
| `POST /api/staff/{id}/password-setup` | Updates the enabled account's security stamp and returns a fresh setup token. | `auth.AspNetUsers` | `auth.AspNetUsers` |
| `GET /api/role-access` | Lists role permissions and the versions used to save edits. The Super Admin profile shows full access. | `auth.AspNetRoles`, `auth.StaffRoleAccess` | — |
| `PUT /api/role-access/{roleId}` | Replaces a standard role's configurable grants after validating prerequisites and the supplied version. A stale version returns HTTP 409. | `auth.AspNetRoles`, `auth.StaffRoleAccess` | `auth.StaffRoleAccess` |

### Fleet, dispatch, and maintenance

For the resource paths below, `GET` on the collection lists records and `POST` creates a record. `GET`, `PUT`, and `DELETE` on `/{id}` read, update, and soft-delete a single record where supported. These reads use `Operations.Read` and writes use `Operations.Write`. Trip expenses use `Billing.Manage` for every action.

| Endpoint | What it does | Reads | Writes |
| --- | --- | --- | --- |
| `/api/vehicles` and `/{id}` | Lists, creates, updates, and soft-deletes vehicle records. Type changes and deletion check for open trips that use the vehicle as primary or attachment. | `Vehicles`. Type changes and deletion can also read `Trips` and `TripVehicleAttachments`. | `Vehicles` |
| `/api/drivers` and `/{id}` | Manages driver profiles and availability. | `Drivers` | `Drivers` |
| `/api/customers` and `/{id}` | Manages customer profiles, contact details, and billing settings. | `Customers` | `Customers` |
| `/api/routes` and `/{id}` | Manages reusable routes with origin, destination, distance, and estimates. | `Routes` | `Routes` |
| `/api/driverassignments` and `/{id}` | Pairs a driver with a powered vehicle. Ending or soft-deleting a current pairing frees both for reassignment. | `DriverAssignments`, `Drivers`, `Vehicles` | `DriverAssignments` |
| `/api/driverdocuments` and `/{id}` | Tracks licence and credential metadata for a driver. | `DriverDocuments`, `Drivers` | `DriverDocuments` |
| `/api/vehicledocuments` and `/{id}` | Tracks registration, permit, insurance, and other document metadata for a vehicle. | `VehicleDocuments`, `Vehicles` | `VehicleDocuments` |
| `/api/vehicleodometers` and `/{id}` | Records and edits dated odometer readings. The list can filter by `vehicleId`. Create and update compare the submitted value with the latest applicable history record. | `VehicleOdometerHistories`, `Vehicles` | `VehicleOdometerHistories` |
| `GET /api/trips` | Lists trips with customer, driver, and primary vehicle details. | `Trips`, `Customers`, `Drivers`, `Vehicles` | — |
| `GET /api/trips/{id}` | Loads trip details, route, attached vehicles, status history, and related operational and billing records used by the detail query. | List tables plus `Routes`, `TripVehicleAttachments`, `TripStatusHistories`, `FuelEntries`, `TripExpenses`, `Invoices` | — |
| `POST /api/trips` | Creates a planned trip with a driver, primary vehicle, and optional trailers or containers. | `Customers`, `Drivers`, `Vehicles` | `Trips`, `TripStatusHistories`, `TripVehicleAttachments` when supplied. |
| `PUT /api/trips/{id}` | Updates a planned trip and replaces its attachments when supplied. | `Trips`, `TripVehicleAttachments`, `Customers`, `Drivers`, `Vehicles` | `Trips`, `TripVehicleAttachments` when the selection changes. |
| `DELETE /api/trips/{id}` | Soft-deletes a planned trip. | `Trips` | `Trips` |
| `POST /api/trips/{id}/start` | Moves a planned trip to `InTransit` and marks the driver and selected vehicles `OnTrip`. An optional start odometer reading must belong to the primary vehicle. | `Trips`, `TripVehicleAttachments`, `Vehicles`, `Drivers`, `VehicleOdometerHistories` when a reading is supplied | `Trips`, `Vehicles`, `Drivers`, `TripStatusHistories` |
| `POST /api/trips/{id}/complete` | Records actual distance, hours, tolls, and applicable fuel, and releases assigned resources. An optional end odometer reading must belong to the primary vehicle. | `Trips`, `TripVehicleAttachments`, `Vehicles`, `Drivers`, `VehicleOdometerHistories` when a reading is supplied | `Trips`, `Vehicles`, `Drivers` when the driver's status changes, `TripStatusHistories` |
| `POST /api/trips/{id}/cancel` | Cancels a planned or in-transit trip and releases resources if it was in transit. | `Trips`, `TripVehicleAttachments`. In-transit cancellation also reads `Vehicles` and `Drivers`. | `Trips`, `TripStatusHistories`. In-transit cancellation also updates `Vehicles` and any driver released. |
| `POST /api/trips/{id}/advance` | Adds to the trip's `AdvanceAmount` and recalculates `BalanceAmount`. | `Trips` | `Trips` |
| `/api/fuelentries` and `/{id}`, plus `GET /api/fuelentries/trip/{tripId}` | Lists or records fuel purchases. Creation requires the trip's fuel-using primary vehicle. A fuel entry can reference an existing odometer reading. | `FuelEntries`, `Trips`, `Vehicles`, `Drivers` | `FuelEntries` |
| `/api/tripexpenses` and `/{id}`, plus `GET /api/tripexpenses/trip/{tripId}` | Lists or records trip expenses. The profitability reports aggregate the amounts by trip. | `TripExpenses`, `Trips` | `TripExpenses` |
| `/api/servicehistories` and `/{id}` | Records service, costs, and an optional odometer reference. | `ServiceHistories`, `Vehicles`, `VehicleOdometerHistories` | `ServiceHistories` |
| `/api/vehiclebreakdowns` and `/{id}` | Records breakdowns with an optional trip link. Creating a breakdown sets the vehicle status to `Breakdown`. | `VehicleBreakdowns`, `Vehicles`, `Trips` | `VehicleBreakdowns`. Creation also updates `Vehicles`. |

[Fleet controllers](../src/FleetOS.API/Controllers/Vehicles) · [Trip service](../src/FleetOS.Infrastructure/Services/Trips/TripService.cs)

### Billing and financing

These endpoints use `Billing.Manage`. The same collection and `/{id}` conventions apply where supported.

| Endpoint | What it does | Reads | Writes |
| --- | --- | --- | --- |
| `/api/invoices` and `/{id}` | Creates a draft invoice for a completed trip and copies its customer ID. Detail shows allocation totals. Updates are allowed before the invoice reaches `Paid`, and deletion applies to drafts. | `Invoices`, `Trips`, `Customers`, `PaymentAllocations` | `Invoices` |
| `/api/payments` and `/{id}` | Records customer payments. List and detail show the allocated and remaining amounts. Updates and deletion require a payment without active allocations. | `Payments`, `Customers`, `PaymentAllocations` | `Payments` |
| `GET /api/paymentallocations` and `GET /api/paymentallocations/{id}` | Lists allocations and identifies the linked payment and invoice. | `PaymentAllocations`, `Payments`, `Invoices` | — |
| `POST /api/paymentallocations` | Applies part or all of a payment to an invoice after checking customer ownership and available balances. Recalculates invoice status and updates the payment audit fields. | `Payments`, `Invoices`, `PaymentAllocations` | `PaymentAllocations`, `Invoices`, `Payments` |
| `PUT /api/paymentallocations/{id}` | Returns a validation error because allocations are immutable. | — | — |
| `DELETE /api/paymentallocations/{id}` | Soft-deletes an allocation and recalculates invoice status from the remaining active allocations. The same payment and invoice pair can be used again. | `PaymentAllocations`, `Invoices`, `Payments` | `PaymentAllocations`, `Invoices`, `Payments` |
| `/api/vehicleloans` and `/{id}`, plus `POST /api/vehicleloans/{id}/change-status` | Manages vehicle loan terms and lifecycle status. | `VehicleLoans`, `Vehicles` | `VehicleLoans` |
| `GET /api/emiinstallments`, `GET /api/emiinstallments/{id}`, `POST /api/emiinstallments`, `POST /api/emiinstallments/{id}/mark-paid`, `DELETE /api/emiinstallments/{id}` | Lists, creates, and soft-deletes loan installments. `mark-paid` records the repayment details and status on the installment. | `EMIs`, `VehicleLoans` | `EMIs` |
| `GET /api/billing-lookups/{resource}` | Returns paginated IDs and labels for `customers`, `vehicles`, `trips`, or `completed-trips`. | `Customers`, `Vehicles`, or `Trips` according to the selected resource. | — |

### Dashboard, reports, and Copilot

Angular's overview uses the dashboard endpoints and its Reports pages use the dashboard and analytics endpoints. Reports return live aggregates from the tables shown. The Admin overview also displays the vehicle maintenance estimates saved by the worker. [Scheduled analytics tables](DATABASE_DESIGN.md#scheduled-analytics-and-forecasts)

| Endpoint | What it does | Reads | Writes |
| --- | --- | --- | --- |
| `GET /api/dashboard/summary` | Returns fleet and driver totals, selected status counts, and the number of trips booked in the current UTC month. | `Vehicles`, `Drivers`, `Trips` | — |
| `GET /api/dashboard/vehicle-status` | Counts vehicles by status. | `Vehicles` | — |
| `GET /api/dashboard/driver-status` | Counts drivers by status. | `Drivers` | — |
| `GET /api/dashboard/recent-trips` | Returns the 10 most recently created trips with vehicle, driver, and customer labels. | `Trips`, `Vehicles`, `Drivers`, `Customers` | — |
| `GET /api/dashboard/maintenance-predictions` | Returns a page with the latest saved estimate per vehicle, ordered by descending risk and then earliest service date. Includes the predicted concern, risk score, estimated service date and remaining kilometres, and calculation time. | `MaintenancePredictions`, `Vehicles` | — |
| `GET /api/dashboard/monthly-profit` | Groups completed trips by booking month and subtracts trip expenses from freight revenue. | `Trips`, `TripExpenses` | — |
| `GET /api/dashboard/revenue-chart` | Groups completed-trip freight revenue by booking month. | `Trips` | — |
| `GET /api/analytics/fuel-consumption` | Sums trip distance and purchased fuel by vehicle and calculates mileage. | `Vehicles`, `Trips`, `FuelEntries` | — |
| `GET /api/analytics/fuel-cost` | Sums recorded fuel purchase costs and calculates fuel cost per kilometre by vehicle. | `Vehicles`, `Trips`, `FuelEntries` | — |
| `GET /api/analytics/trip-profitability` | Uses freight revenue and trip expenses to calculate profit and margin by trip. | `Trips`, `TripExpenses`, `Customers` | — |
| `GET /api/analytics/driver-scores` | Computes live scores using completed trips, fuel efficiency, and trip-linked breakdowns. | `Drivers`, `Trips`, `VehicleBreakdowns` | — |
| `GET /api/analytics/fleet-kpis` | Calculates fleet utilization, freight revenue per vehicle, average trip profit margin, and mileage from trips with recorded fuel. | `Vehicles`, `Trips`, `TripExpenses` | — |
| `POST /api/ai/chat` | Sends the submitted JSON string to the configured chat provider and returns the generated reply. | — | — |

Monthly profit, revenue chart, fuel cost, trip profitability, and fleet KPIs require `Billing.Manage`. Maintenance predictions require `Maintenance.Predictions`, and Copilot requires `Copilot.Use`. The other dashboard and analytics endpoints require `Operations.Read`. [Dashboard queries](../src/FleetOS.Infrastructure/Repositories/DashboardRepository.cs) · [Analytics queries](../src/FleetOS.Infrastructure/Repositories/AnalyticsRepository.cs) · [Chat service](../src/FleetOS.AI/Services/AiChatService.cs)

## Verification

Run the HTTP integration tests with `dotnet test FleetOS.sln`. The suite creates and removes isolated databases on SQL Server LocalDB. Set `FLEETOS_TEST_SQL_SERVER` to use another SQL Server instance where your Windows account can create test databases.
