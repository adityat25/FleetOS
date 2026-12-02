# FleetOS entity and table review

FleetOS maps 24 fleet entities and 8 staff and Identity entities to SQL Server. The operational tables each have a current purpose. The cleanup candidates are unused AI classes, stale or unwritten columns, and scheduled analytics tables whose output currently has no application reader. Billing and dispatch have integrity issues that can be fixed within the existing table structure.

The table inventory uses the physical names from a fresh SQL Server LocalDB database after applying both EF Core migration sets. The fleet tables use `dbo` in that database. [Database design](DATABASE_DESIGN.md) · [API data flow](MODULES.md#api-data-flow)

## Fleet entities

Each fleet table uses a GUID `Id` primary key except `TripVehicleAttachments`, which uses `(TripId, VehicleId)`. A question mark marks an optional foreign key. [Fleet model snapshot](../src/FleetOS.Infrastructure/Migrations/FleetDbContextModelSnapshot.cs)

| Entity | SQL table | Foreign keys | Purpose and assessment |
| --- | --- | --- | --- |
| `Vehicle` | `dbo.Vehicles` | — | Fleet register for powered vehicles and towable assets. `VehicleNumber` is unique. Keep the register and review the stale `CurrentOdometer` column. |
| `Driver` | `dbo.Drivers` | — | Operational driver profile and status. `DriverCode` is unique. Keep it separate from staff accounts. |
| `DriverAssignment` | `dbo.DriverAssignments` | `DriverId` → `Drivers`, `VehicleId` → `Vehicles` | Tracks standing pairings and release history. A trip stores its own dispatch assignment. Keep the table and fix how deletion frees a current pairing. |
| `VehicleDocument` | `dbo.VehicleDocuments` | `VehicleId` → `Vehicles` | Vehicle permits, insurance, and other document metadata. Keep the vehicle-specific types and owner relationship. |
| `DriverDocument` | `dbo.DriverDocuments` | `DriverId` → `Drivers` | Driver licences and other credentials. Keep the table and fix the mapping from `DocumentPath` to the API response. |
| `VehicleOdometerHistory` | `dbo.VehicleOdometerHistories` | `VehicleId` → `Vehicles` | Dated readings referenced by trips, fuel purchases, service history, and maintenance predictions. Keep it as the source for current and historical readings. |
| `Customer` | `dbo.Customers` | — | Customer and billing profile referenced by trips, invoices, and payments. `CustomerCode` is unique. Payment terms and credit limit are currently stored as profile data. |
| `Route` | `dbo.Routes` | — | Reusable origin, destination, and distance. `RouteCode` is unique. A trip keeps its own origin and destination so route edits preserve historical trip details. |
| `Trip` | `dbo.Trips` | `CustomerId` → `Customers`, `DriverId` → `Drivers`, `VehicleId` → `Vehicles`, `RouteId?` → `Routes`, `StartOdometerHistoryId?` and `EndOdometerHistoryId?` → `VehicleOdometerHistories` | Dispatch record with a unique `TripNumber`, status, actual readings, and freight. Keep it and review dormant planning fields and odometer validation. |
| `TripStatusHistory` | `dbo.TripStatusHistories` | `TripId` → `Trips` | Records creation, start, completion, and cancellation events. Keep the event history alongside the current `Trips.TripStatus`. |
| `TripVehicleAttachment` | `dbo.TripVehicleAttachments` | `TripId` → `Trips`, `VehicleId` → `Vehicles` | Links trailers and containers to a trip. Stores the selected vehicle number and type as a snapshot. Keep the composite key and links. |
| `FuelEntry` | `dbo.FuelEntries` | `TripId` → `Trips`, `VehicleId` → `Vehicles`, `DriverId` → `Drivers`, `VehicleOdometerHistoryId?` → `VehicleOdometerHistories` | Fuel purchase transaction with quantity and cost. Live fuel reports and expense forecasting read these rows. Keep it and validate related readings and driver semantics. |
| `TripExpense` | `dbo.TripExpenses` | `TripId` → `Trips` | Booked trip costs used by profit reports. Keep the ledger and define how fuel purchases and actual tolls become booked costs. |
| `ServiceHistory` | `dbo.ServiceHistories` | `VehicleId` → `Vehicles`, `VehicleOdometerHistoryId?` → `VehicleOdometerHistories` | Service events, costs, and follow-up information used by maintenance and forecasting. Keep it and validate odometer ownership. |
| `VehicleBreakdown` | `dbo.VehicleBreakdowns` | `VehicleId` → `Vehicles`, `TripId?` → `Trips` | Incident, downtime, and repair cost. Driver scoring and maintenance jobs use this history. Keep it and validate the optional trip relationship. |
| `Invoice` | `dbo.Invoices` | `TripId` → `Trips`, `CustomerId` → `Customers` | Billing record for a completed trip. Unique `TripId` enforces one invoice row per trip. Keep it and fix balance and status handling. |
| `Payment` | `dbo.Payments` | `CustomerId` → `Customers` | Customer receipt that can be split across several invoices. Keep it and fix the response date and balance mapping. |
| `PaymentAllocation` | `dbo.PaymentAllocations` | `PaymentId` → `Payments`, `InvoiceId` → `Invoices` | Links a receipt to an invoice with an amount. Keep it for partial and split payments. Align the unique payment and invoice pair with the correction workflow. |
| `VehicleLoan` | `dbo.VehicleLoans` | `VehicleId` → `Vehicles` | Vehicle financing agreement, lender, and loan terms. The agreement can have many installment rows. Keep it. |
| `EMIInstallment` | `dbo.EMIs` | `VehicleLoanId` → `VehicleLoans` | Individual due and paid installments. `(VehicleLoanId, InstallmentNumber)` is unique. Keep it separate from loan terms and clarify replacement after deletion. |
| `DriverScore` | `dbo.DriverScores` | `DriverId` → `Drivers` | Daily worker output. The live driver score endpoint calculates a separate score from operational data. Choose which score users need before consolidating. |
| `FuelAnalytics` | `dbo.FuelAnalytics` | `VehicleId` → `Vehicles` | Monthly worker output keyed by vehicle, year, and month. The live fuel reports query trips and fuel purchases. Retain for historical reporting if it has a consumer. |
| `ExpenseForecast` | `dbo.ExpenseForecasts` | `VehicleId` → `Vehicles` | Weekly generation of next-month forecasts from fuel, service, and loan installments. Retain if planning will read those results. |
| `MaintenancePrediction` | `dbo.MaintenancePredictions` | `VehicleId` → `Vehicles` | Daily service timing and risk estimates based on mileage, service, and breakdown history. Retain if maintenance planning will read those results. |

## Staff and Identity entities

| Entity | SQL table | Keys and links | Purpose and assessment |
| --- | --- | --- | --- |
| `StaffUser` | `auth.AspNetUsers` | `Id`, unique normalized email | Staff sign-in, password hash, security stamp, lockout, and enabled state. Keep it. |
| `IdentityRole<Guid>` | `auth.AspNetRoles` | `Id`, unique normalized name | Defines Admin, Operations, Finance, and Viewer. Keep it. |
| `IdentityUserRole<Guid>` | `auth.AspNetUserRoles` | `(UserId, RoleId)` → `AspNetUsers` and `AspNetRoles`, unique `UserId` | Enforces one role per staff account. Keep it. |
| `StaffSession` | `auth.StaffSessions` | `Id`, `StaffUserId` → `AspNetUsers` | Holds refresh token hash, security stamp, and expiry deadlines. Used for rotation and revocation. Keep it. |
| `IdentityUserClaim<Guid>` | `auth.AspNetUserClaims` | SQL `Id`, `UserId` → `AspNetUsers` | Identity store for account-specific claims. Keep the framework mapping. |
| `IdentityRoleClaim<Guid>` | `auth.AspNetRoleClaims` | SQL `Id`, `RoleId` → `AspNetRoles` | Identity store for role claims. Keep the framework mapping. |
| `IdentityUserLogin<Guid>` | `auth.AspNetUserLogins` | `(LoginProvider, ProviderKey)`, `UserId` → `AspNetUsers` | Identity store for external logins. FleetOS currently exposes password sign-in. Keep the framework mapping. |
| `IdentityUserToken<Guid>` | `auth.AspNetUserTokens` | `(UserId, LoginProvider, Name)`, `UserId` → `AspNetUsers` | Identity token store. FleetOS uses `StaffSessions` for browser refresh sessions. Keep the framework mapping. |

[Identity model and role seeds](../src/FleetOS.Infrastructure/Authentication/FleetIdentityDbContext.cs) · [Staff session implementation](../src/FleetOS.API/Authentication/StaffSessions.cs)

## Migration and job storage

These tables belong to EF Core and Hangfire. The EF migration history tables live in `FleetOSDb`. The `HangFire` tables live in `FleetOSJobsDb`. [Database design](DATABASE_DESIGN.md#hangfire-job-storage)

| SQL tables | Role |
| --- | --- |
| `dbo.__EFMigrationsHistory`, `auth.__IdentityMigrations` | Record the applied fleet and Identity migrations. |
| `HangFire.Schema` | Hangfire storage schema version. |
| `HangFire.Job`, `HangFire.State`, `HangFire.JobParameter`, `HangFire.JobQueue`, `HangFire.Server` | Jobs, execution state, parameters, queued work, and worker registration. |
| `HangFire.Hash`, `HangFire.List`, `HangFire.Set`, `HangFire.Counter`, `HangFire.AggregatedCounter` | Hangfire scheduling metadata, internal collections, and counters. |

## Issues reproduced on SQL Server

| Priority | Tables | Observed behavior | Proposed correction |
| --- | --- | --- | --- |
| High | `Payments` | Both payment list and detail failed to map `Payment.PaymentDate` from `DateOnly` to the DTO's `DateTime`. EF saved the date successfully through its own conversion. | Align the entity and response date types or configure an explicit response conversion. Test both read endpoints with saved payments. [Payment DTO](../src/FleetOS.Application/Features/Billings/DTOs/PaymentDto.cs) · [SQL mapping](../src/FleetOS.Infrastructure/Persistence/Billing/PaymentConfiguration.cs) |
| High | `Invoices`, `PaymentAllocations` | With 60 applied to a 100 invoice, the list returned paid 0 and outstanding 100. Detail returned paid 60 and outstanding 40. The list query leaves out allocation rows. | Project the active allocation sum in the list and use the same calculation in detail. The payment list query also needs its allocation totals once the date mapping works. [Invoice repository](../src/FleetOS.Infrastructure/Repositories/InvoiceRepository.cs) · [Payment repository](../src/FleetOS.Infrastructure/Repositories/PaymentRepository.cs) |
| High | `Invoices`, `PaymentAllocations` | Removing the 40 allocation from a fully paid 100 invoice left an active 60 allocation. Detail showed the 60 but the stored status became `Draft`. The delete path recalculates from an incomplete collection. | Recalculate from all active allocations during removal. Include them during invoice edits as well, and validate total changes against allocated money. [Allocation repository](../src/FleetOS.Infrastructure/Repositories/PaymentAllocationRepository.cs) · [Invoice service](../src/FleetOS.Infrastructure/Services/Billings/InvoiceService.cs) |
| High | `PaymentAllocations` | Recreating a deleted payment and invoice pair failed with SQL Server error `2601`. The unique index includes soft-deleted rows. | Choose between restoring the original link and enforcing uniqueness for active links only. Return a handled conflict when the chosen rule blocks a request. [Allocation service](../src/FleetOS.Infrastructure/Services/Billings/PaymentAllocationService.cs) · [Unique index](../src/FleetOS.Infrastructure/Persistence/Billing/PaymentAllocationConfiguration.cs) |
| High | `DriverAssignments` | After a current assignment was soft-deleted, creating the same pairing failed with SQL Server error `2601`. The hidden row kept `IsCurrent = 1`, which still matched both unique index filters. | Release the pairing on deletion or have the indexes apply only to current, non-deleted rows. Account for already soft-deleted current assignments. [Assignment service](../src/FleetOS.Infrastructure/Services/Vehicles/DriverAssignmentService.cs) · [Assignment indexes](../src/FleetOS.Infrastructure/Persistence/Drivers/DriverAssignmentConfiguration.cs) |
| High | `Trips`, `VehicleOdometerHistories` | A trip for vehicle A successfully started with an odometer reading belonging to vehicle B. The foreign key checks that the reading exists. | Check ownership against the primary vehicle on start and completion. Apply the same rule when fuel and service records reference a reading. [Trip service](../src/FleetOS.Infrastructure/Services/Trips/TripService.cs) · [Fuel service](../src/FleetOS.Infrastructure/Services/Trips/FuelEntryService.cs) · [Service history service](../src/FleetOS.Infrastructure/Services/Vehicles/ServiceHistoryService.cs) |
| Medium | `DriverDocuments` | A saved `DocumentPath` was returned as a null `DocumentFilePath` in document detail. | Map the stored path explicitly to the response field so the UI can display it and preserve it during edits. [Driver document mapping](../src/FleetOS.Application/Features/Drivers/Mappings/DriverProfile.cs) |
| Medium | `Vehicles`, `VehicleOdometerHistories` | Saving an odometer reading of 500 left `Vehicles.CurrentOdometer` at 0. | Derive the current value from the latest valid history row. Preserve any older vehicle-level readings during migration if they are the only reading available. [Odometer service](../src/FleetOS.Infrastructure/Services/Vehicles/VehicleOdometerService.cs) · [Vehicle model](../src/FleetOS.Domain/Entities/Vehicles/Vehicle.cs) |

## Additional rules to settle

- **Invoice and payment numbering.** Both services generate numbers from UTC timestamps to the second. The unique indexes can reject a second invoice or payment created in that same second. Use a collision-safe numbering scheme that fits the business requirements. The invoice and EMI services also use default soft-delete filters in their existence checks while their unique trip and installment keys include deleted rows. Decide whether deletion reserves those keys or permits a replacement. [Invoice service](../src/FleetOS.Infrastructure/Services/Billings/InvoiceService.cs) · [Payment service](../src/FleetOS.Infrastructure/Services/Billings/PaymentService.cs) · [Installment service](../src/FleetOS.Infrastructure/Services/Vehicles/EMIInstallmentService.cs)
- **Allocation concurrency.** The service checks payment and invoice balances before saving. The unique pair key covers duplicate links, while two requests for different links can read the same available balance. Protect both balances through a shared concurrency rule and test simultaneous requests. [Allocation service](../src/FleetOS.Infrastructure/Services/Billings/PaymentAllocationService.cs)
- **Dispatch and breakdowns.** Breakdown creation checks that the optional trip exists. It accepts a vehicle outside that trip's primary vehicle and attachments. Trip completion or cancellation can also set a vehicle from `Breakdown` to `Available`. Decide which vehicle states should persist after dispatch releases the vehicle. [Breakdown service](../src/FleetOS.Infrastructure/Services/Vehicles/VehicleBreakdownService.cs) · [Trip service](../src/FleetOS.Infrastructure/Services/Trips/TripService.cs)
- **Trip cost reporting.** Profit reports use `TripExpenses.Amount`. Fuel purchases and actual tolls are stored separately. Define whether the expense ledger receives those amounts automatically or through manual entries, and account for each cost once. [Profit query](../src/FleetOS.Infrastructure/Repositories/TripFinancialQuery.cs) · [Trip expense types](../src/FleetOS.Domain/Enums/TripExpenseTypeEnum.cs)
- **Monthly fuel results.** The fuel worker inserts the first eligible row in the current UTC month and skips it on subsequent runs. Later trips in that month can be missing from the stored result. If the monthly table is retained, define whether it represents a fixed snapshot or a period total that updates. [Fuel analytics worker](../src/FleetOS.BackgroundJobs/Services/FuelAnalyticsService.cs)

## Unmapped types and cleanup candidates

| Candidate | SQL table or column | Assessment |
| --- | --- | --- |
| `AISession` | — | Unmapped conversation header. Remove the class if chat history is outside the product scope. |
| `AISessionMessage` | — | Unmapped conversation message. Review together with `AISession`. |
| `AISessionUsage` | — | Unmapped token and usage record. Review together with the session and message classes. |
| `AIToolExecution` | — | Unmapped tool execution record. The current chat handler forwards a prompt to the provider. Remove the class if tool execution logging is outside the product scope. |
| `VehicleDetails` | — | In-use value record passed to vehicle creation and updates. Keep it as code without a separate table. |
| Four worker result models | — | `DriverScoreResult`, `FuelAnalyticsResult`, `ExpenseForecastResult`, and `MaintenancePredictionResult` have no usages outside their declarations. The workers persist mapped analytics entities directly. These classes are code-only removal candidates. |
| `PaymentStatusEnum` | — | Unused enum. Payment allocation totals are calculated from active links, and invoice state uses `InvoiceStatusEnum`. This enum is a code-only removal candidate. |
| `BaseEntity.IsActive` | `IsActive` on entities derived from `BaseEntity` | The fleet query filter uses `IsDeleted`. Current workflows use domain-specific statuses for availability and lifecycle. Consider retiring this flag after checking for existing inactive rows and external SQL consumers. |
| `Vehicle.CurrentOdometer` | `dbo.Vehicles.CurrentOdometer` | Strong column-removal candidate once the history table is the agreed source and any legacy values are accounted for. |
| Unwritten trip planning fields | `dbo.Trips.TripReferenceNo`, `MaterialName`, `PlannedStartDate`, `PlannedEndDate`, `PlannedDistanceKm`, `ExpectedTravelHours`, `ExpectedTollAmount`, `ExpectedFuelLiters` | Current trip create and update paths leave these at their defaults. `ExpectedFuelLiters` is read by the fuel worker. Wire up the fields that the planning and reporting workflows need, and review the rest for removal. |
| Four scheduled analytics entities | `dbo.DriverScores`, `dbo.FuelAnalytics`, `dbo.ExpenseForecasts`, `dbo.MaintenancePredictions` | Registered jobs write all four. Current dashboard and report endpoints compute from operational tables, and no application reader for these results was found in the repository. Check external consumers and retention requirements before deciding whether to connect the results or retire their jobs and tables. |

[AI entities](../src/FleetOS.Domain/Entities/AI) · [Current chat service](../src/FleetOS.AI/Services/AiChatService.cs) · [Worker models](../src/FleetOS.BackgroundJobs/Models) · [Live analytics queries](../src/FleetOS.Infrastructure/Repositories/AnalyticsRepository.cs) · [Fleet query filter](../src/FleetOS.Infrastructure/Persistence/FleetDbContext.cs)

## Verification

All four existing API integration tests passed. In an isolated SQL Server LocalDB database, all 32 mapped tables matched their EF Core primary keys and all 41 foreign key column mappings. Names and nullability matched for all 423 mapped columns. The reproduced issues used the registered FleetOS services against this database.
