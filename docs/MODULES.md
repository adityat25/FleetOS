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
| Fleet and driver records | Trucks, drivers, truck and driver documents, driver assignments, and odometer readings |
| Customers and routes | Customer profiles and reusable routes for trip planning |
| Trip operations | Trip creation, start, completion, cancellation, advances, status history, fuel entries, and trip expenses |
| Maintenance | Truck service history and breakdown tracking, with scheduled maintenance predictions |
| Billing and financing | Invoices for completed trips, customer payments, payment allocations, truck loans, and EMI installment tracking |
| Dashboard and analytics | Fleet and driver status, recent trips, fuel consumption and cost, operational KPIs, trip profitability, and monthly financial reports |
| Background jobs | Daily fuel analytics, driver scores, and maintenance predictions, plus weekly expense forecasts |
| Staff access | Invite-only accounts, same-origin cookie sign-in, password setup and recovery, role policies, and audit stamping on fleet records |
| AI Copilot | Admin-only chat through a configured OpenAI-compatible provider. An embedding and Qdrant retrieval service is also available in the AI project |

## Application architecture

```mermaid
flowchart TB
    Client["Same-origin web client"] -->|HTTPS and session cookie| API["FleetOS.API"]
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

FleetOS uses ASP.NET Core Identity with secure, HTTP-only cookies for same-origin HTTPS clients. Staff accounts have one of four roles and use GUIDs for user and role IDs.

| Role | Access |
| --- | --- |
| Admin | Staff administration, all fleet modules, AI chat, and Hangfire |
| Operations | Manage trucks, drivers, assignments, routes, customers, trips, and related operational records |
| Finance | Manage invoices, payments, allocations, trip expenses, truck loans, and installments. Read financial reports |
| Viewer | Read operational records and summaries. Financial values are omitted from shared responses |

### First administrator

Set `ConnectionStrings:DefaultConnection` and provide `Auth:BootstrapAdmin:Email` and `Auth:BootstrapAdmin:Password` through user secrets for local development or your deployment's secret configuration. The password must be 12–128 characters and meet Identity's password rules.

```powershell
dotnet dev-certs https --trust
dotnet run --project src/FleetOS.API -- --bootstrap-admin
dotnet run --project src/FleetOS.API --launch-profile https
```

The bootstrap command applies the Identity migrations and creates the first administrator only. Clear the bootstrap password from your secret configuration after the account is created. The Development profile applies both SQL Server migration sets at startup. For a deployed environment, apply `FleetDbContext` and `FleetIdentityDbContext` migrations before starting the API.

### Browser requests

1. Request `GET /api/auth/csrf` over HTTPS and keep the response cookie. Send the returned `token` in the `X-CSRF-TOKEN` header on POST, PUT, PATCH, and DELETE requests, with cookies enabled.
2. Send `POST /api/auth/login` with `email` and `password`. Fetch a fresh CSRF token after sign-in because the token is bound to the current user. Use `GET /api/auth/me` for the current GUID, role, and permissions. Send `POST /api/auth/logout` to end the browser session.
3. As Admin, use `GET /api/staff/roles` to obtain role GUIDs. Send `POST /api/staff/invitations` with `email` and `roleId`. Give the returned `userId` and one-time `token` to the intended staff member through a private channel. They send both values and their chosen `password` to `POST /api/auth/set-password`.
4. Use `PUT /api/staff/{id}` with `roleId` and `isEnabled` to manage access. `POST /api/staff/{id}/password-setup` issues a fresh one-time token for an enabled account. Tokens expire after 24 hours. Role changes and disabling an account revoke its existing cookies.

The Admin role can open `/hangfire/` on the API's HTTPS origin. The background worker uses the same SQL Server job storage.

Run the HTTP integration test with `dotnet test FleetOS.sln`. The test creates and removes an isolated database on SQL Server LocalDB. Set `FLEETOS_TEST_SQL_SERVER` to use another SQL Server instance where your Windows account can create test databases.
