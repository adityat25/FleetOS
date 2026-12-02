# FleetOS database design

FleetOS uses two SQL Server databases. `FleetOSDb` stores fleet records and staff identity. `FleetOSJobsDb` stores Hangfire queues, schedules, and execution state. [Project overview](MODULES.md) · [API data flow](MODULES.md#api-data-flow) · [Entity and table review](ENTITY_REVIEW.md)

| Database | SQL area | Owner | Data |
| --- | --- | --- | --- |
| `FleetOSDb` | Fleet tables in the default schema | `FleetDbContext` | Vehicles, drivers, routes, trips, customers, maintenance, billing, and analytics |
| `FleetOSDb` | `auth` schema | `FleetIdentityDbContext` | Staff accounts, roles, configurable grants, claims, and active session state |
| `FleetOSJobsDb` | `HangFire` schema | Hangfire SQL Server storage | Queued jobs, execution history, schedules, and worker state |

The diagrams use physical table and column names and show selected fields. `PK` marks the primary key, `FK` marks a foreign key, and `UK` marks a unique key. `guid` represents SQL Server's `uniqueidentifier` type. A circle marks zero, a bar marks one, and a crow's foot marks many. A solid line means the foreign key contributes to the child table's primary key. [Mermaid ER notation](https://mermaid.js.org/syntax/entityRelationshipDiagram.html)

## Vehicle register migration

`GeneralizeFleetVehicles` adds vehicle types, optional seat capacity, and trip attachments. `RenameVehicleSchema` brings SQL table and column names into line with the vehicle models. It renames the existing tables and columns in place, preserving rows, IDs, and relationships. Filtered unique indexes enforce uniqueness for non-null registration, chassis, and engine identifiers. [Mixed-fleet migration](../src/FleetOS.Infrastructure/Migrations/20261201034356_GeneralizeFleetVehicles.cs) · [Schema rename migration](../src/FleetOS.Infrastructure/Migrations/20261201182721_RenameVehicleSchema.cs)

| API entity | SQL Server table | Vehicle link or identifier column |
| --- | --- | --- |
| Vehicle | `Vehicles` | `VehicleNumber` holds the vehicle number. |
| Vehicle document | `VehicleDocuments` | `VehicleId` references `Vehicles.Id`. |
| Vehicle odometer reading | `VehicleOdometerHistories` | `VehicleId` references `Vehicles.Id`. |
| Vehicle breakdown | `VehicleBreakdowns` | `VehicleId` references `Vehicles.Id`. |
| Vehicle loan | `VehicleLoans` | `VehicleId` references `Vehicles.Id`. |
| Trip attachment | `TripVehicleAttachments` | `VehicleId` references `Vehicles.Id`. `VehicleNumber` stores the identifier at selection time. |

Back up the database before rollout. Apply the `FleetDbContext` migrations through `FixAllocationAndAssignmentIntegrity` before starting the updated API and background worker. Rolling back `RenameVehicleSchema` restores the previous identifiers. Rolling back `GeneralizeFleetVehicles` also requires that all records fit the previous schema.

## Trips and their lifecycle

```mermaid
erDiagram
    direction TB
    Customers ||..o{ Trips : CustomerId
    Vehicles ||..o{ Trips : VehicleId
    Drivers ||..o{ Trips : DriverId
    Routes |o..o{ Trips : RouteId
    Trips ||..o{ TripStatusHistories : TripId
    Trips ||..o{ TripExpenses : TripId
    Trips ||--o{ TripVehicleAttachments : TripId
    Vehicles ||--o{ TripVehicleAttachments : VehicleId

    Customers {
        guid Id PK
        string CustomerCode UK
        string CustomerName
    }
    Vehicles {
        guid Id PK
        string VehicleNumber UK
        string VehicleType
        string VehicleStatus
    }
    Drivers {
        guid Id PK
        string DriverCode UK
    }
    Routes {
        guid Id PK
        string RouteCode UK
        decimal DistanceKm
    }
    Trips {
        guid Id PK
        string TripNumber UK
        guid CustomerId FK
        guid VehicleId FK
        guid DriverId FK
        guid RouteId FK "optional"
        string TripStatus
        decimal LoadWeight "optional"
        string WeightUnit "optional"
    }
    TripStatusHistories {
        guid Id PK
        guid TripId FK
        string TripStatus
        datetime2 StatusDate
    }
    TripExpenses {
        guid Id PK
        guid TripId FK
        string ExpenseType
        decimal Amount
    }
    TripVehicleAttachments {
        guid TripId PK, FK
        guid VehicleId PK, FK
        string VehicleNumber
        string VehicleType
    }
```

Each trip belongs to one customer, a primary vehicle, and one driver. `Trips.VehicleId` identifies the primary vehicle. `TripVehicleAttachments` uses `(TripId, VehicleId)` as its primary key and stores a snapshot of each attached vehicle's number and type. The route is optional because the trip stores its own source and destination. Creating, starting, completing, or cancelling a trip adds a `TripStatusHistories` row. Starting a trip updates the vehicle and driver statuses in the same save as the trip and history. Completion and in-transit cancellation release the selected vehicles and change the driver to available if the driver was on a trip. Expenses link directly to the trip and are used in profitability reporting.

## Fuel entries and odometer readings

```mermaid
erDiagram
    direction TB
    Vehicles ||..o{ VehicleOdometerHistories : VehicleId
    Vehicles ||..o{ FuelEntries : VehicleId
    Drivers ||..o{ FuelEntries : DriverId
    Trips ||..o{ FuelEntries : TripId
    VehicleOdometerHistories |o..o{ Trips : StartOdometerHistoryId
    VehicleOdometerHistories |o..o{ Trips : EndOdometerHistoryId
    VehicleOdometerHistories |o..o{ FuelEntries : VehicleOdometerHistoryId

    Vehicles {
        guid Id PK
        bigint CurrentOdometer
    }
    Drivers {
        guid Id PK
    }
    Trips {
        guid Id PK
        guid StartOdometerHistoryId FK "optional"
        guid EndOdometerHistoryId FK "optional"
        decimal ActualFuelLiters "optional"
    }
    VehicleOdometerHistories {
        guid Id PK
        guid VehicleId FK
        datetime2 ReadingDate
        bigint OdometerReading
    }
    FuelEntries {
        guid Id PK
        guid TripId FK
        guid VehicleId FK
        guid DriverId FK
        guid VehicleOdometerHistoryId FK "optional"
        decimal QuantityLiters
        decimal TotalAmount
    }
```

`Vehicles.CurrentOdometer` holds the vehicle-level value. The odometer API saves dated readings in `VehicleOdometerHistories`. Trip start and completion can link to a reading for the trip's primary vehicle. A fuel purchase can save a reference in `FuelEntries.VehicleOdometerHistoryId`. Each fuel entry also holds its trip, primary vehicle, and driver IDs. Trip completion can save a fuel total in `Trips.ActualFuelLiters` for vehicles that use recorded fuel.

## Driver assignments and documents

```mermaid
erDiagram
    direction TB
    Drivers ||..o{ DriverAssignments : DriverId
    Vehicles ||..o{ DriverAssignments : VehicleId
    Drivers ||..o{ DriverDocuments : DriverId
    Vehicles ||..o{ VehicleDocuments : VehicleId

    Drivers {
        guid Id PK
    }
    Vehicles {
        guid Id PK
    }
    DriverAssignments {
        guid Id PK
        guid DriverId FK
        guid VehicleId FK
        datetime2 AssignedDate
        datetime2 ReleasedDate "optional"
        bit IsCurrent
    }
    DriverDocuments {
        guid Id PK
        guid DriverId FK
        date ExpiryDate "optional"
    }
    VehicleDocuments {
        guid Id PK
        guid VehicleId FK
        date ExpiryDate
    }
```

`DriverAssignments` records the history of driver–vehicle pairings. Filtered unique indexes enforce at most one current, non-deleted row per driver and per vehicle. Soft deletion frees both for a new assignment. Trips store their driver and vehicle directly.

## Maintenance and breakdowns

```mermaid
erDiagram
    direction TB
    Vehicles ||..o{ ServiceHistories : VehicleId
    VehicleOdometerHistories |o..o{ ServiceHistories : VehicleOdometerHistoryId
    Vehicles ||..o{ VehicleBreakdowns : VehicleId
    Trips |o..o{ VehicleBreakdowns : TripId

    Vehicles {
        guid Id PK
    }
    VehicleOdometerHistories {
        guid Id PK
    }
    Trips {
        guid Id PK
    }
    ServiceHistories {
        guid Id PK
        guid VehicleId FK
        guid VehicleOdometerHistoryId FK "optional"
        datetime2 ServiceDate
    }
    VehicleBreakdowns {
        guid Id PK
        guid VehicleId FK
        guid TripId FK "optional"
        datetime2 BreakdownDate
    }
```

A service record always belongs to a vehicle and optionally links to an odometer reading. A breakdown always belongs to a vehicle and can link to the trip during which it occurred. On creation, the breakdown and the vehicle's new `Breakdown` status are saved together.

## Invoices, payments, and allocations

```mermaid
erDiagram
    direction TB
    Customers ||..o{ Invoices : CustomerId
    Trips ||..o| Invoices : TripId
    Customers ||..o{ Payments : CustomerId
    Invoices ||..o{ PaymentAllocations : InvoiceId
    Payments ||..o{ PaymentAllocations : PaymentId

    Customers {
        guid Id PK
    }
    Trips {
        guid Id PK
    }
    Invoices {
        guid Id PK
        guid TripId FK, UK
        guid CustomerId FK
        string InvoiceNumber UK
        decimal TotalAmount
        string Status
    }
    Payments {
        guid Id PK
        guid CustomerId FK
        string PaymentNumber UK
        datetime2 PaymentDate
        decimal TotalAmount
    }
    PaymentAllocations {
        guid Id PK
        guid PaymentId FK
        guid InvoiceId FK
        decimal AllocatedAmount
    }
```

The invoice API creates a draft for a completed trip and takes the customer ID from the trip. The unique `Invoices.TripId` key allows at most one invoice row per trip. A payment belongs to the customer and can be split across that customer's invoices. For example, one payment of 1,000 can be allocated as 600 to one invoice and 400 to another.

Each allocation joins one payment and one invoice. The database permits one active row per `(PaymentId, InvoiceId)` pair. Soft-deleted allocations retain their history and allow a replacement for the same pair. The allocation service checks customer ownership and available balances. Creating or deleting an allocation updates the payment audit fields and recalculates invoice status from all active allocations.

`FixAllocationAndAssignmentIntegrity` updates the filtered unique indexes and reconciles existing invoice statuses against their allocation history. Rollback requires data that fits the previous uniqueness rules. [Integrity migration](../src/FleetOS.Infrastructure/Migrations/20261202025829_FixAllocationAndAssignmentIntegrity.cs)

## Vehicle loans and installments

```mermaid
erDiagram
    direction LR
    Vehicles ||..o{ VehicleLoans : VehicleId
    VehicleLoans ||..o{ EMIs : VehicleLoanId

    Vehicles {
        guid Id PK
        string VehicleNumber UK
    }
    VehicleLoans {
        guid Id PK
        guid VehicleId FK
        decimal LoanAmount
        int TenureMonths
    }
    EMIs {
        guid Id PK
        guid VehicleLoanId FK
        int InstallmentNumber
        date DueDate
        decimal EMIAmount
        string Status
    }
```

A vehicle can have several loan records. Each EMI installment belongs to a loan, so the vehicle is reached through `VehicleLoans.VehicleId`. The pair `(VehicleLoanId, InstallmentNumber)` is unique.

## Scheduled analytics and forecasts

```mermaid
erDiagram
    direction LR
    Drivers ||..o{ DriverScores : DriverId
    Vehicles ||..o{ FuelAnalytics : VehicleId
    Vehicles ||..o{ ExpenseForecasts : VehicleId
    Vehicles ||..o{ MaintenancePredictions : VehicleId

    Drivers {
        guid Id PK
    }
    DriverScores {
        guid Id PK
        guid DriverId FK
        datetime2 CalculatedAt
        decimal EfficiencyScore
    }
    Vehicles {
        guid Id PK
    }
    FuelAnalytics {
        guid Id PK
        guid VehicleId FK
        int Year
        int Month
        decimal Mileage
    }
    ExpenseForecasts {
        guid Id PK
        guid VehicleId FK
        int ForecastYear
        int ForecastMonth
        decimal PredictedExpense
    }
    MaintenancePredictions {
        guid Id PK
        guid VehicleId FK
        datetime2 PredictedServiceDate
        decimal RiskScore
    }
```

The worker reads operational data through the repositories and saves results to these tables. The dashboard and report APIs aggregate current operational rows. [Report data flow](MODULES.md#dashboard-reports-and-copilot)

| Scheduled job | Operational input tables | Output table | Result |
| --- | --- | --- | --- |
| Fuel analytics, daily | `Vehicles`, `Trips` | `FuelAnalytics` | Inserts one row per eligible vehicle and UTC year/month using completed trips with positive actual fuel. Existing monthly rows are skipped. |
| Driver scoring, daily | `Drivers`, `Trips`, `VehicleBreakdowns` | `DriverScores` | Inserts or updates the driver's score using completed trips, freight revenue, fuel efficiency, and breakdown count. |
| Maintenance predictions, daily | `Vehicles`, `VehicleOdometerHistories`, `ServiceHistories`, `VehicleBreakdowns` | `MaintenancePredictions` | Inserts or updates predicted service timing, risk, and reasons for eligible vehicles. The overview reads the latest prediction per vehicle for viewers with `Maintenance.Predictions`. |
| Expense forecasts, weekly | `Vehicles`, `FuelEntries`, `ServiceHistories`, `VehicleLoans`, `EMIs` | `ExpenseForecasts` | Inserts or updates the next month's forecast for each eligible vehicle using fuel, service, and installment history. |

## Staff accounts, roles, and sessions

The tables below belong to the `auth` schema. `AspNetUsers` holds staff identities with password hashes, account status, and lockout data. `AspNetRoles` is seeded with Super Admin, Admin, Operations, Finance, and Viewer.

```mermaid
erDiagram
    direction LR
    AspNetUsers ||--o| AspNetUserRoles : UserId
    AspNetRoles ||--o{ AspNetUserRoles : RoleId
    AspNetUsers ||..o{ AspNetUserClaims : UserId
    AspNetRoles ||..o{ AspNetRoleClaims : RoleId
    AspNetUsers ||..o{ AspNetUserLogins : UserId
    AspNetUsers ||--o{ AspNetUserTokens : UserId
    AspNetUsers ||..o{ StaffSessions : StaffUserId
    AspNetRoles ||--o| StaffRoleAccess : RoleId

    AspNetUsers {
        guid Id PK
        string NormalizedEmail UK
        bit IsEnabled
    }
    AspNetRoles {
        guid Id PK
        string NormalizedName UK
    }
    AspNetUserRoles {
        guid UserId PK, FK, UK
        guid RoleId PK, FK
    }
    AspNetUserClaims {
        guid Id PK
        guid UserId FK
        string ClaimType
    }
    AspNetRoleClaims {
        guid Id PK
        guid RoleId FK
        string ClaimType
    }
    AspNetUserLogins {
        string LoginProvider PK
        string ProviderKey PK
        guid UserId FK
    }
    AspNetUserTokens {
        guid UserId PK, FK
        string LoginProvider PK
        string Name PK
    }
    StaffSessions {
        guid Id PK
        guid StaffUserId FK
        string SecurityStamp
        string RefreshTokenHash
        datetimeoffset IdleExpiresAt
        datetimeoffset AbsoluteExpiresAt
    }
    StaffRoleAccess {
        guid RoleId PK, FK
        int Grants
        rowversion Version
    }
```

The unique index on `AspNetUserRoles.UserId` limits an account to one role. The staff workflow assigns that role during invitation. Multiple staff accounts can share the same role. Staff accounts and operational drivers are independent records. Fleet audit fields such as `CreatedBy` and `UpdatedBy` store the signed-in staff GUID as text or a system actor for jobs.

`AddStaffSessions` creates `auth.StaffSessions` with an index on `StaffUserId`. The server stores the refresh token's hash, the account's security stamp at sign-in, and idle and absolute expiry deadlines. Refresh updates the hash on the session row. Logout and refresh replay remove the row. Staff role, enabled-state, and password changes update the account security stamp so sessions tied to the previous stamp fail validation. A hard delete of a staff account cascades to that account's sessions. [Staff sessions migration](../src/FleetOS.Infrastructure/Authentication/Migrations/20261201041116_AddStaffSessions.cs) · [Authentication endpoints](MODULES.md#staff-and-sessions)

`AddSuperAdminAndRoleAccess` creates one `auth.StaffRoleAccess` row per standard role. `Grants` stores the enabled permission flags and `Version` is used to reject conflicting edits. Super Admin's full access is built into the authorization policy. The migration preserves existing staff role assignments. [Role access migration](../src/FleetOS.Infrastructure/Authentication/Migrations/20261202043706_AddSuperAdminAndRoleAccess.cs)

## Hangfire job storage

```mermaid
erDiagram
    direction LR
    Job ||..o{ State : JobId
    Job ||..o{ JobParameter : JobId
```

These are Hangfire's declared job foreign keys. Other package-owned tables include `JobQueue` for queued work and `Server` for worker registration. Both the API dashboard and worker use `ConnectionStrings:HangfireConnection` for these tables. The worker uses `ConnectionStrings:DefaultConnection` for its operational inputs and the four fleet analytics output tables above. [Background jobs setup](MODULES.md#background-jobs-setup)

## Changes and deletion

Fleet entities derived from `BaseEntity` share audit fields and an `IsDeleted` flag. The fleet context applies a global query filter to hide soft-deleted rows during normal reads. Updating a planned trip's vehicle selection can remove rows from `TripVehicleAttachments`. Trip, driver, and vehicle concurrency checks protect dispatch updates when the underlying records change during a request. The EF Core snapshots give the full column definitions, index filters, and delete rules. [Fleet snapshot](../src/FleetOS.Infrastructure/Migrations/FleetDbContextModelSnapshot.cs) · [Identity snapshot](../src/FleetOS.Infrastructure/Authentication/Migrations/FleetIdentityDbContextModelSnapshot.cs)
