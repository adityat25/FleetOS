# FleetOS database design

FleetOS uses SQL Server for fleet records, staff identity, and the Hangfire job store. [Project overview](MODULES.md)

| SQL area | Owner | Data |
| --- | --- | --- |
| Fleet tables in the default schema | `FleetDbContext` | Vehicles, drivers, routes, trips, customers, maintenance, billing, and analytics |
| `auth` schema | `FleetIdentityDbContext` | Staff accounts, roles, claims, and Identity storage |
| `HangFire` schema | Hangfire SQL Server storage | Queued jobs, execution history, schedules, and worker state |

The diagrams use physical table and column names and show selected fields. `PK` marks the primary key, `FK` marks a foreign key, and `UK` marks a unique key. `guid` represents SQL Server's `uniqueidentifier` type. A circle marks zero, a bar marks one, and a crow's foot marks many. A solid line means the foreign key contributes to the child table's primary key. [Mermaid ER notation](https://mermaid.js.org/syntax/entityRelationshipDiagram.html)

## Vehicle register migration

The domain and API use vehicles. SQL Server keeps the original `Trucks` table and truck-named foreign keys so existing IDs, links, audit history, and indexes stay in place. The migration adds `VehicleType` and optional seat capacity. Existing trailer and container categories set the corresponding vehicle types. Other existing categories retain the Truck type. Registration, chassis, and engine identifiers remain unique when supplied.

Back up the database before rollout. Apply `GeneralizeFleetVehicles` before starting the updated API and background worker. Deploy both against the upgraded schema before entering mixed-fleet records. The down migration refuses a schema rollback when the database contains attachments, new vehicle types, or fields the previous schema cannot represent. Use the pre-upgrade backup for that rollback.

## Trips and their lifecycle

```mermaid
erDiagram
    direction TB
    Customers ||..o{ Trips : CustomerId
    Trucks ||..o{ Trips : TruckId
    Drivers ||..o{ Trips : DriverId
    Routes |o..o{ Trips : RouteId
    Trips ||..o{ TripStatusHistories : TripId
    Trips ||..o{ TripExpenses : TripId
    Trips ||--o{ TripVehicleAttachments : TripId
    Trucks ||--o{ TripVehicleAttachments : VehicleId

    Customers {
        guid Id PK
        string CustomerCode UK
        string CustomerName
    }
    Trucks {
        guid Id PK
        string TruckNumber UK
        string VehicleType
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
        guid TruckId FK
        guid DriverId FK
        guid RouteId FK "optional"
        string TripStatus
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

Each trip belongs to one customer, a primary vehicle, and one driver. Attachment rows hold trailer and container IDs and a snapshot of their identifiers. The route is optional because the trip stores its own source and destination. Creating, starting, completing, or cancelling a trip adds a status history record. Expenses link directly to the trip and are used in profitability reporting.

## Fuel entries and odometer readings

```mermaid
erDiagram
    direction TB
    Trucks ||..o{ TruckOdometerHistories : TruckId
    Trucks ||..o{ FuelEntries : TruckId
    Drivers ||..o{ FuelEntries : DriverId
    Trips ||..o{ FuelEntries : TripId
    TruckOdometerHistories |o..o{ Trips : StartOdometerHistoryId
    TruckOdometerHistories |o..o{ Trips : EndOdometerHistoryId
    TruckOdometerHistories |o..o{ FuelEntries : TruckOdometerHistoryId

    Trucks {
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
    }
    TruckOdometerHistories {
        guid Id PK
        guid TruckId FK
        datetime2 ReadingDate
        bigint OdometerReading
    }
    FuelEntries {
        guid Id PK
        guid TripId FK
        guid TruckId FK
        guid DriverId FK
        guid TruckOdometerHistoryId FK "optional"
        decimal QuantityLiters
        decimal TotalAmount
    }
```

The truck stores its current reading. Each odometer history row records a reading at a point in time. A trip can reference separate readings for departure and arrival. A fuel entry stores its own trip, truck, and driver references and can link to the reading recorded at refuelling.

## Driver assignments and documents

```mermaid
erDiagram
    direction TB
    Drivers ||..o{ DriverAssignments : DriverId
    Trucks ||..o{ DriverAssignments : TruckId
    Drivers ||..o{ DriverDocuments : DriverId
    Trucks ||..o{ TruckDocuments : TruckId

    Drivers {
        guid Id PK
    }
    Trucks {
        guid Id PK
    }
    DriverAssignments {
        guid Id PK
        guid DriverId FK
        guid TruckId FK
        datetime2 AssignedDate
        datetime2 ReleasedDate "optional"
        bit IsCurrent
    }
    DriverDocuments {
        guid Id PK
        guid DriverId FK
        date ExpiryDate "optional"
    }
    TruckDocuments {
        guid Id PK
        guid TruckId FK
        date ExpiryDate
    }
```

`DriverAssignments` records the history of driver–truck pairings. Filtered unique indexes enforce at most one row with `IsCurrent = 1` per driver and per truck. Trips store their driver and truck directly.

## Maintenance and breakdowns

```mermaid
erDiagram
    direction TB
    Trucks ||..o{ ServiceHistories : TruckId
    TruckOdometerHistories |o..o{ ServiceHistories : TruckOdometerHistoryId
    Trucks ||..o{ TruckBreakdowns : TruckId
    Trips |o..o{ TruckBreakdowns : TripId

    Trucks {
        guid Id PK
    }
    TruckOdometerHistories {
        guid Id PK
    }
    Trips {
        guid Id PK
    }
    ServiceHistories {
        guid Id PK
        guid TruckId FK
        guid TruckOdometerHistoryId FK "optional"
        datetime2 ServiceDate
    }
    TruckBreakdowns {
        guid Id PK
        guid TruckId FK
        guid TripId FK "optional"
        datetime2 BreakdownDate
    }
```

A service record always belongs to a truck and optionally links to an odometer reading. A breakdown always belongs to a truck and can link to the trip during which it occurred.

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

A completed trip can generate an invoice. The unique `Invoices.TripId` key allows at most one invoice per trip. A payment belongs to the customer and can be split across that customer's invoices. For example, one payment of 1,000 can be allocated as 600 to one invoice and 400 to another.

Each allocation joins one payment and one invoice. The database permits one row per `(PaymentId, InvoiceId)` pair. The allocation service checks that both records belong to the same customer and that the amount fits the available payment balance and the invoice's outstanding amount.

## Vehicle loans and installments

```mermaid
erDiagram
    direction LR
    Trucks ||..o{ TruckLoans : TruckId
    TruckLoans ||..o{ EMIs : TruckLoanId

    Trucks {
        guid Id PK
        string TruckNumber UK
    }
    TruckLoans {
        guid Id PK
        guid TruckId FK
        decimal LoanAmount
        int TenureMonths
    }
    EMIs {
        guid Id PK
        guid TruckLoanId FK
        int InstallmentNumber
        date DueDate
        decimal EMIAmount
        string Status
    }
```

A vehicle can have several loan records. Each EMI installment belongs to a loan, so the vehicle is reached through `TruckLoans.TruckId`. The pair `(TruckLoanId, InstallmentNumber)` is unique.

## Scheduled analytics and forecasts

```mermaid
erDiagram
    direction LR
    Drivers ||..o{ DriverScores : DriverId
    Trucks ||..o{ FuelAnalytics : TruckId
    Trucks ||..o{ ExpenseForecasts : TruckId
    Trucks ||..o{ MaintenancePredictions : TruckId

    Drivers {
        guid Id PK
    }
    DriverScores {
        guid Id PK
        guid DriverId FK
        datetime2 CalculatedAt
        decimal EfficiencyScore
    }
    Trucks {
        guid Id PK
    }
    FuelAnalytics {
        guid Id PK
        guid TruckId FK
        int Year
        int Month
        decimal Mileage
    }
    ExpenseForecasts {
        guid Id PK
        guid TruckId FK
        int ForecastYear
        int ForecastMonth
        decimal PredictedExpense
    }
    MaintenancePredictions {
        guid Id PK
        guid TruckId FK
        datetime2 PredictedServiceDate
        decimal RiskScore
    }
```

The worker reads operational data through the repositories and saves results to these tables. Fuel analytics have one row per truck and year/month. Expense forecasts have one row per truck and forecast year/month. Dashboard and analytics endpoints also query operational records directly for reports such as trip profitability and monthly revenue.

## Staff accounts and roles

The tables below belong to the `auth` schema. `AspNetUsers` holds staff identities with password hashes, account status, and lockout data. `AspNetRoles` is seeded with Admin, Operations, Finance, and Viewer.

```mermaid
erDiagram
    direction LR
    AspNetUsers ||--o| AspNetUserRoles : UserId
    AspNetRoles ||--o{ AspNetUserRoles : RoleId
    AspNetUsers ||..o{ AspNetUserClaims : UserId
    AspNetRoles ||..o{ AspNetRoleClaims : RoleId
    AspNetUsers ||..o{ AspNetUserLogins : UserId
    AspNetUsers ||--o{ AspNetUserTokens : UserId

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
```

The unique index on `AspNetUserRoles.UserId` limits an account to one role. The staff workflow assigns that role during invitation. Multiple staff accounts can share the same role. Staff accounts and operational drivers are independent records. Fleet audit fields such as `CreatedBy` and `UpdatedBy` store the signed-in staff GUID as text or a system actor for jobs. Those columns are plain audit values.

## Hangfire job storage

```mermaid
erDiagram
    direction LR
    Job ||..o{ State : JobId
    Job ||..o{ JobParameter : JobId
```

These are Hangfire's declared job foreign keys. Other package-owned tables include `JobQueue` for queued work and `Server` for worker registration. The worker stores its business output in the four fleet analytics tables above.

## Changes and deletion

Fleet entities share audit fields and an `IsDeleted` flag. The fleet context applies a global query filter to hide soft-deleted rows during normal reads. The EF Core snapshots give the full column definitions, index filters, and delete rules. [Fleet snapshot](../src/FleetOS.Infrastructure/Migrations/FleetDbContextModelSnapshot.cs) ? [Identity snapshot](../src/FleetOS.Infrastructure/Authentication/Migrations/FleetIdentityDbContextModelSnapshot.cs)
