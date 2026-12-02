# FleetOS entity and table review

FleetOS maps 24 fleet entities and 9 staff and Identity entities to SQL Server. The operational tables each have a current purpose. The cleanup candidates are unused AI classes, stale or unwritten columns, and scheduled analytics tables whose output currently has no application reader. The plan gives the implementation order after the Chromium fixes. [Remaining table plan](#remaining-table-plan)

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
| `MaintenancePrediction` | `dbo.MaintenancePredictions` | `VehicleId` → `Vehicles` | Daily service timing and risk estimates based on mileage, service, and breakdown history. The Admin overview reads the latest saved estimate per vehicle. |

## Staff and Identity entities

| Entity | SQL table | Keys and links | Purpose and assessment |
| --- | --- | --- | --- |
| `StaffUser` | `auth.AspNetUsers` | `Id`, unique normalized email | Staff sign-in, password hash, security stamp, lockout, and enabled state. Keep it. |
| `IdentityRole<Guid>` | `auth.AspNetRoles` | `Id`, unique normalized name | Defines Super Admin, Admin, Operations, Finance, and Viewer. Keep it. |
| `StaffRoleAccess` | `auth.StaffRoleAccess` | `RoleId` → `AspNetRoles`, row version | Stores configurable permission flags for Admin, Operations, Finance, and Viewer. |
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

This table records the original observations. The Chromium retest verified the payment reads and picker, invoice balances and status, allocation recreation, driver reassignment, trip start and completion odometer ownership, and driver document editing. The vehicle-level odometer and the remaining fuel and service checks are in the plan below. [Chromium retest](CHROMIUM_TEST_REPORT.md#targeted-retest-results)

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
- **Allocation concurrency coverage.** The service now uses optimistic concurrency on both invoices and payments. The integration test exercises simultaneous requests for the same pair. Add complementary tests where different links compete for the same payment or invoice balance. [Allocation service](../src/FleetOS.Infrastructure/Services/Billings/PaymentAllocationService.cs) · [Integration tests](../tests/FleetOS.API.Tests/RecordIntegrityTests.cs)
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
| Three scheduled analytics entities | `dbo.DriverScores`, `dbo.FuelAnalytics`, `dbo.ExpenseForecasts` | Registered jobs write these results. The driver and fuel reports calculate their results from operational tables. Check external consumers and retention requirements before deciding whether to connect the stored results or retire their jobs and tables. |

[AI entities](../src/FleetOS.Domain/Entities/AI) · [Current chat service](../src/FleetOS.AI/Services/AiChatService.cs) · [Worker models](../src/FleetOS.BackgroundJobs/Models) · [Live analytics queries](../src/FleetOS.Infrastructure/Repositories/AnalyticsRepository.cs) · [Fleet query filter](../src/FleetOS.Infrastructure/Persistence/FleetDbContext.cs)

## Remaining table plan

This plan covers the existing FleetOS tables after the Chromium fixes and the move of Hangfire storage to `FleetOSJobsDb`. Fleet operations, Identity, and scheduled analytics results use `FleetOSDb`. Start with phases 1 and 2. The reporting and cleanup changes depend on the decisions in each phase. [Database ownership](DATABASE_DESIGN.md) · [API reads and writes](MODULES.md#api-data-flow)

### 1. Enforce vehicle and trip relationships

| Tables | Plan | Acceptance checks |
| --- | --- | --- |
| `FuelEntries`, `ServiceHistories`, `VehicleOdometerHistories` | Use the trip odometer ownership rule when creating or editing fuel and service records. Filter each odometer picker by the record's vehicle. Agree whether the fuel entry's driver represents the assigned driver or the driver who handled refuelling. Audit existing linked readings and correct confirmed mismatches. | A reading from another vehicle or a deleted reading is rejected on both writes. A matching reading and an omitted reading both work. Driver validation follows the agreed rule. |
| `VehicleBreakdowns`, `Vehicles`, `Trips`, `TripVehicleAttachments`, `TripStatusHistories` | On create and edit, require a selected trip to contain the breakdown vehicle as its primary vehicle or an attachment. Release vehicles still marked `OnTrip` on completion or cancellation. Define how operations clears a breakdown before dispatching the vehicle again. | An unrelated trip and vehicle pair is rejected. A breakdown on an attached vehicle is accepted. Completing or cancelling the trip preserves the affected vehicle's `Breakdown` status, releases the other vehicles, and records the trip status event. |

### 2. Protect finance records and reconcile trip costs

| Tables | Plan | Acceptance checks |
| --- | --- | --- |
| `Invoices`, `Payments`, `Trips` | Generate collision-safe invoice and payment numbers with database-enforced uniqueness. Confirm the required number format and whether gaps are acceptable before choosing the generator. Agree whether a deleted draft reserves the trip's invoice slot or can be replaced by a new draft. Preserve issued references and historical rows either way. | Concurrent requests for different trips or receipts get distinct numbers. A second active invoice for the same trip returns a handled response. The deleted-draft behavior matches the agreed rule on fresh and upgraded databases. |
| `VehicleLoans`, `EMIs` | Agree how an unpaid installment can be corrected and how a recorded payment can be reversed. Align the service existence check and the unique `(VehicleLoanId, InstallmentNumber)` rule with that workflow. Preserve paid installment history and use a handled response for a duplicate request. | Duplicate installments are rejected clearly. Correction and reversal checks protect the payment date, amount, penalty, and reference on historical installments. |
| `PaymentAllocations`, `Invoices`, `Payments` | Verify that the current concurrency handling covers different allocation pairs competing for the same payment or invoice. | Under simultaneous requests, total allocations remain within both balances and invoice list and detail show the same amounts. |
| `TripExpenses`, `FuelEntries`, `Trips` | Agree with Finance whether recorded fuel and actual toll should feed the trip expense ledger. Use `TripExpenses` as the proposed accounting source for profitability. If fuel or toll is posted automatically, link the entry to its source and reconcile existing manual entries before enabling the change. | The dashboard and trip profit report count each cost once. If automated posting is enabled, changing, deleting, or retrying a source update produces the correct total. |

### 3. Decide which scheduled results to expose

| Tables | Plan | Acceptance checks |
| --- | --- | --- |
| `FuelAnalytics` | Confirm whether reports need monthly history. If retained, recalculate the row for the same vehicle, year, and month when inputs change. Define the reporting timezone and whether a closed period can be refreshed. Keep fuel consumed during trips distinct from fuel purchased. | Rerunning with the same input leaves one row and the same totals. Adding an eligible trip updates that month's result if the period can be refreshed. |
| `DriverScores` | Confirm whether operations needs a live score, a stored score, or both. If both represent the same metric, share the scoring calculation and label the stored result with its calculation date. | With a common input window and inputs, the live and stored results agree when they represent the same metric. |
| `MaintenancePredictions` | The overview shows the latest prediction per vehicle with its reason, estimated service date, estimated remaining kilometres, risk, and generation time. | Rerunning the worker refreshes the saved estimate. Users with `Maintenance.Predictions` can read it on the overview. |
| `ExpenseForecasts` | Confirm whether Finance needs the projected fuel, service, and installment totals. Define which loan statuses and due dates count in the forecast period before exposing the result. | A forecast agrees with a known set of input records. Rerunning for the same vehicle and period updates the existing result. |

For each result, confirm its application or external consumer and retention period before deciding whether to keep or retire the job and table. A retirement starts by stopping writes and exporting any history that must be retained.

### 4. Clean up columns after the data checks

| Tables or code | Plan | Acceptance checks |
| --- | --- | --- |
| `Vehicles.CurrentOdometer`, `VehicleOdometerHistories` | Make the latest valid dated reading the source for current mileage. Find vehicles with a legacy mileage and no usable history. Backfill only readings with a known date and source, and review ambiguous records before any column removal. | Current mileage agrees with the latest valid history. The upgrade preserves legacy mileage and historical reading IDs. |
| `Trips` planning columns | Check for existing values and confirm which planning fields users need. Settle the `ExpectedFuelLiters` dependency with the fuel analytics decision before changing it. Add API and form support for the fields that are kept. | Kept fields round-trip through trip create, edit, and detail. Each column considered for removal has a documented data and dependency check. |
| `IsActive` columns | Check deployed data for inactive, non-deleted rows and check reports, integrations, and external SQL consumers. If eligible for removal, migrate the meaning of those rows to the appropriate lifecycle status before dropping the flag. | The migration preserves record visibility and lifecycle behavior for active, inactive, and deleted data. |
| Unmapped AI and worker types, `PaymentStatusEnum` | Confirm references and planned use. Remove unused code in a code-only change. | The solution builds and the existing endpoints and jobs still pass their relevant checks. |

### Tables to retain

Keep `Customers`, `Routes`, `Drivers`, and `VehicleDocuments` as their current operational records. Retain `DriverAssignments`, `DriverDocuments`, `TripVehicleAttachments`, and `TripStatusHistories` for their existing workflows and history. Keep the `auth` tables and migration histories under EF Core and Identity ownership, and the `HangFire` tables under Hangfire ownership in `FleetOSJobsDb`. [Table inventory](#fleet-entities) · [API flows](MODULES.md#api-data-flow)

### Delivery and verification

1. Audit affected rows read-only before changing rules or constraints. Record which existing records can be corrected automatically and which need review.
2. Add focused SQL Server integration tests for the written rules. Where the UI changes, rerun the associated create, edit, or report workflows in Chromium.
3. For schema changes, test the migration on a fresh database and on a copy containing representative historical and soft-deleted records. Verify that IDs, links, and financial totals are preserved.
4. Update the API read and write table, the database design, and the Chromium report as each batch is verified.

## Verification

At the time of the original review, four API integration tests passed. In an isolated SQL Server LocalDB database, all 32 mapped tables matched their EF Core primary keys and all 41 foreign key column mappings. Names and nullability matched for all 423 mapped columns. The reproduced issues used the registered FleetOS services against this database. [Chromium report](CHROMIUM_TEST_REPORT.md)
