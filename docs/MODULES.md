# FleetOS project overview

FleetOS is a .NET 10 backend with an ASP.NET Core API, a Hangfire worker, and SQL Server persistence through EF Core. [Database design](DATABASE_DESIGN.md)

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
| AI Copilot | Admin-only chat through a configured OpenAI-compatible provider. An embedding and Qdrant retrieval service is also available in the AI project |

## Application architecture

```mermaid
flowchart TB
    Client["Same-origin web client"] -->|HTTPS, JWT and refresh cookie| API["FleetOS.API"]
    API -->|Fleet requests| Services["Fleet services"]
    Services --> Persistence["Repositories and FleetDbContext"]
    Persistence --> FleetSql[("SQL Server fleet tables")]
    API -->|Staff accounts and sign-in| Identity["Identity and FleetIdentityDbContext"]
    Identity --> AuthSql[("SQL Server auth schema")]
    API -->|Admin chat| Chat["FleetOS.AI chat client"]
    Chat --> Provider["Configured chat provider"]
    API -->|Admin dashboard| JobsSql[("SQL Server HangFire schema")]
    Worker["FleetOS.BackgroundJobs"] -->|Scheduled execution| JobsSql
    Worker -->|Reads fleet data and writes results| Persistence
```

Services depend on repository interfaces and a scoped unit of work. EF Core implementations use the same fleet context for related changes in a request or job. The API initializes the `fleet-copilot` collection in Qdrant at startup. The current chat handler sends the submitted prompt directly to the chat provider.

| Project | Responsibility |
| --- | --- |
| `FleetOS.API` | HTTP routes, cookie and CSRF handling, authorization policies, staff audit stamping, and the admin Hangfire dashboard |
| `FleetOS.Application` | Service and repository interfaces, DTOs, pagination models, and mappings |
| `FleetOS.Domain` | Fleet entities, enums, and domain rules for creation and updates |
| `FleetOS.Infrastructure` | Service and repository implementations, EF Core contexts, migrations, and Identity account storage |
| `FleetOS.BackgroundJobs` | Hangfire worker and scheduled analytics and forecasting services |
| `FleetOS.AI` | Chat, embedding, and Qdrant clients and services |
| `FleetOS.API.Tests` | SQL Server integration tests for authentication, authorization, and account lifecycle |

## Staff authentication

FleetOS uses ASP.NET Core Identity for staff accounts. Angular keeps short-lived JWT access tokens in memory and sends them as `Authorization: Bearer <accessToken>` to the same-origin API. The browser stores the rotating refresh token in a secure, HTTP-only, same-site cookie. Staff accounts have one of four roles and use GUIDs for user and role IDs.

| Role | Access |
| --- | --- |
| Admin | Staff administration, all fleet modules, AI chat, and Hangfire |
| Operations | Manage vehicles, drivers, assignments, routes, customers, trips, and related operational records |
| Finance | Manage invoices, payments, allocations, trip expenses, vehicle loans, and installments. Read financial reports |
| Viewer | Read operational records and summaries. Financial values are omitted from shared responses |

### First administrator

Set `ConnectionStrings:DefaultConnection` and provide `Auth:BootstrapAdmin:Email` and `Auth:BootstrapAdmin:Password` through user secrets for local development or your deployment's secret configuration. The password must be 12–128 characters and meet Identity's password rules.

```powershell
dotnet dev-certs https --trust
dotnet run --project src/FleetOS.API -- --bootstrap-admin
dotnet run --project src/FleetOS.API --launch-profile https
```

The bootstrap command applies the Identity migrations and creates the first administrator only. Clear the bootstrap password from your secret configuration after the account is created. The Development profile applies both SQL Server migration sets at startup. For a deployed environment, apply `FleetDbContext` and `FleetIdentityDbContext` migrations before starting the API.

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
2. Send `POST /api/auth/login` with `email` and `password`. A successful response is `200 OK` with `accessToken`, `expiresAt`, and `sessionId`. Use `GET /api/auth/me` with the bearer token to read the current GUID, role, and permissions.
3. To renew, fetch a fresh CSRF token and POST to the returned `refreshUrl` with cookies enabled. Send the current `sessionId` to keep renewal tied to the same login. On page reload the browser cookie can restore the session. Reusing a rotated refresh token revokes the session. `POST /api/auth/logout` revokes its tokens and clears the cookies.
4. As Admin, use `GET /api/staff/roles` to obtain role GUIDs. Send `POST /api/staff/invitations` with `email` and `roleId`. Give the returned `userId` and one-time `token` to the intended staff member through a private channel. They send both values and their chosen `password` to `POST /api/auth/set-password`.
5. Use `PUT /api/staff/{id}` with `roleId` and `isEnabled` to manage access. `POST /api/staff/{id}/password-setup` issues a fresh one-time token for an enabled account. Password setup tokens expire after 24 hours. Role changes, disabling an account, and password resets invalidate the affected sessions.

The Admin role can open `/hangfire/` on the API's HTTPS origin. The background worker uses the same SQL Server job storage.

## Mixed fleet

Use `/api/vehicles` for the vehicle register. The register supports server-side search by identifier, registration, make, or model and filtering by vehicle type. Vehicle documents, loans, breakdowns, and odometer records use `vehicleId`. The legacy truck routes and truck-named JSON properties remain available for clients during the transition.

A new trip selects one powered vehicle and can include trailer and container IDs in `attachedVehicleIds`. A planned trip's attachments can be edited. Send an empty array to clear them, or omit the field to preserve them on an update. Starting a trip checks availability for the driver and each selected vehicle. Completing or cancelling an active trip releases the selected vehicles. Cargo weight and unit can be supplied together when relevant. Fuel readings apply to vehicles that use the fuel-volume workflow, with electric trips using distance and travel time.

Run the HTTP integration test with `dotnet test FleetOS.sln`. The test creates and removes an isolated database on SQL Server LocalDB. Set `FLEETOS_TEST_SQL_SERVER` to use another SQL Server instance where your Windows account can create test databases.
