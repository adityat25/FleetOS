# FleetOS Chromium test report

**Run date** 2 December 2026 IST

**Initial run** 20 of 28 scenarios passed. Eight failed, including two checks affected by the same Payments defect.

**Targeted retest after fixes** All 8 previously failing scenarios passed in Chromium. The 20 scenarios that passed initially were outside the targeted retest.

## Targeted retest results

The retest ran on 2 December 2026 IST in Chromium `143.0.7499.4` against the published app over HTTPS with a fresh SQL Server LocalDB database. It used the seeded Admin account and synthetic records.

| Check | Result | Verified behavior |
| --- | --- | --- |
| Payments list and detail | Pass | A saved receipt opened in detail and appeared in the list with its payment date. |
| Payment picker | Pass | The allocation form offered the saved receipt and successfully applied it to the invoice. |
| Invoice balance mismatch | Pass | Allocating 60 to a 100 invoice left 40 outstanding in both the list and detail. |
| Invoice status after allocation deletion | Pass | Deleting the 40 allocation from a fully paid invoice left it `Partially paid`, with 60 paid and 40 outstanding. |
| Allocation recreation | Pass | The same payment and invoice pair could be recreated after deletion. A second active allocation for that pair returned HTTP 400. |
| Driver reassignment | Pass | Deleting the current assignment let the operator assign the same driver to the same vehicle again. |
| Cross-vehicle odometer | Pass | Start and completion pickers offered readings for the trip's primary vehicle. Both API actions rejected another vehicle's reading with HTTP 400 and accepted a reading for the trip vehicle. |
| Driver document location | Pass | The saved document location appeared when the editor was reopened and could be updated. |

All seven API integration tests and six Angular unit tests passed. The SQL Server tests covered upgrading a database with historical deletions and stale invoice status, plus concurrent allocation creation. The Angular build and API publish passed. The EF model matches the latest migration. [Database migration and data behavior](DATABASE_DESIGN.md)

## Initial run

FleetOS started over HTTPS with Qdrant offline. Sign-in, mixed-fleet dispatch, role permissions, live reports, and mobile navigation passed. After a payment saved, both read endpoints returned HTTP 500 and the allocation form could not list the payment. Separate checks also found inconsistent invoice balances and status.

## Test environment

| Item | Configuration |
| --- | --- |
| Browser | Chromium `143.0.7499.4` with Playwright. Desktop at 1440 × 1000 and mobile viewport at 390 × 844. |
| Application | Published Angular production build served by ASP.NET Core over HTTPS. The API ran in Development with the current working-tree changes, including the development admin seed and Qdrant startup fix. |
| Data | Isolated SQL Server LocalDB database with synthetic staff, vehicles, trips, and billing records. Fleet and Identity migrations ran before testing. |
| Integrations | Qdrant offline. Copilot used a local OpenAI-compatible test provider. The Hangfire worker used the same isolated database. |

Browser actions covered the main screens and form submissions. Authenticated requests from the browser context checked data, permissions, and billing edge cases behind those screens. Some checks were repeated in fresh browser sessions after a workstation interruption. The results below use the completed reruns.

## Passing workflows

| Area | Scenarios | Verified behavior |
| --- | --- | --- |
| Startup and sessions | 3 | A protected page redirected to sign-in. Invalid credentials returned HTTP 401. The seeded Admin signed in by username and returned to the original page. Reload restored the session and rotated the secure, HTTP-only refresh cookie. Seven retired API paths returned HTTP 404 and the current vehicle billing lookup returned the requested vehicle. |
| Fleet, trips, and maintenance | 4 | Created an electric van, trailer, container, diesel vehicles, route, odometer history, vehicle insurance record, service record, and breakdown. Vehicle search and type filtering worked. Planned a trip, removed and restored an attachment, started the trip, and completed it. Dispatch reserved all three assets and completion released them. The electric trip omitted fuel volume. A diesel fuel purchase appeared under the trip filter and produced 6 km/L in the report data. |
| Invoices and financing | 2 | A 25 toll against 500 freight yielded 475 trip profit. The completed-trip picker created a 100 draft invoice. Created a vehicle loan and installment and recorded the installment as paid. |
| Overview, reports, Copilot, and jobs | 4 | The overview rendered metrics and all seven report requests returned HTTP 200. Copilot displayed a reply returned through the API and the local provider. Admin opened Hangfire. Chromium showed four recurring job definitions and a registered worker. |
| Staff and roles | 5 | Invited a Viewer in the UI and confirmed account activation and email sign-in. Viewer could read fleet data and was denied create, billing, and Hangfire access. Finance used billing lookups and received HTTP 403 on the Vehicles API. Operations could open the vehicle editor and was denied billing. Disabling the Viewer revoked their session. |
| Browser UX | 2 | The mobile menu opened the Vehicles list without page-level horizontal overflow. Automated axe scans of sign-in, overview, and Vehicles returned zero WCAG 2 and 2.1 A/AA violations. The mixed-fleet scenario also passed an automated scan of the mobile trip form. The list recovered from an injected HTTP 500 on retry, the unknown route displayed its error page, and sign-out revoked access. |

## Failed checks

| Check | Priority | How to reproduce | Observed result | Expected result |
| --- | --- | --- | --- | --- |
| Payments list and detail | High | Create a customer payment, then open its detail and the Payments list. | Creation succeeded. Both read requests returned HTTP 500. The list displayed **Unable to load records**. | The saved payment appears in the list and detail. |
| Payment picker | High | Save a payment, open **Add payment allocation**, and open the Payment selector. | The picker displayed **Options unavailable**. It depends on the failing Payments list. | The saved payment is selectable. |
| Invoice balance mismatch | High | Apply 60 to a 100 invoice, then compare the invoice list and detail. | The list reported 100 outstanding. Detail reported 60 paid and 40 outstanding. | Both displays report 40 outstanding. |
| Invoice status after allocation deletion | High | Fully pay a 100 invoice with allocations of 60 and 40. Delete the 40 allocation. | The invoice showed `Draft` while 60 remained paid and 40 outstanding. | The invoice shows `Partially paid`. |
| Allocation recreation | High | Recreate an allocation for a payment and invoice pair after deleting the original. | Creation returned HTTP 500. | The workflow supports recreating the allocation or returns a clear conflict if the original pair is reserved. |
| Driver reassignment | High | Delete a current assignment, then assign the same driver to the same vehicle. | Deletion succeeded. Creating the replacement returned HTTP 500. | Deletion frees the pairing or gives the operator a clear release workflow. |
| Cross-vehicle odometer | High | Add a 500 km reading for a pickup, then select that reading when starting a van trip. | The picker offered the pickup reading. Start returned HTTP 200 and the van trip entered `In transit`. | The picker offers readings for the selected vehicle and the API rejects a reading from another vehicle. |
| Driver document location | Medium | Create a driver document with a location, then reopen it for editing. | The edit form displayed an empty **Document location** field. | The previously saved location is shown. |

The entity review records the original findings behind these failed checks. [Entity and table review](ENTITY_REVIEW.md#issues-reproduced-on-sql-server)

## Supporting checks and coverage limits

- The Angular production build, ASP.NET Core publish, five SQL Server API integration tests, and six Angular unit tests passed.
- The initial Hangfire checks covered dashboard access, recurring definitions, and worker registration.
- Copilot coverage used a deterministic local reply. Live provider behavior and Qdrant vector operations remain open validation areas.
- Mobile coverage used a Chromium viewport. The automated accessibility checks cover the listed screens.

## Dedicated jobs database follow-up

Chromium `143.0.7499.4` connected to the published API with an isolated fleet database and a separate Hangfire database. An Admin saw the worker and all four recurring schedules, then used **Trigger now** for `maintenance-prediction`. The jobs database recorded `Succeeded`. The fleet database stored the prediction linked to the test vehicle. SQL Server checks confirmed that the fleet database had no `HangFire` schema and the jobs database had no vehicle or maintenance prediction tables. [Background jobs setup](MODULES.md#background-jobs-setup)

## Admin maintenance predictions follow-up

Chromium `143.0.7499.4` verified the Admin overview on the published app with isolated fleet and jobs databases. The panel showed its empty state before a Hangfire run. After the run, it showed a vehicle with missing service history and another with 500 km remaining before service, with their estimated dates, risk scores, and vehicle links. A vehicle without odometer readings had no prediction. The panel recovered from an injected HTTP 500 and fit a 390 px viewport. A Viewer saw the regular overview, made no prediction request, and received HTTP 403 when calling the endpoint directly. [Dashboard API flow](MODULES.md#dashboard-reports-and-copilot)

## Super Admin and Role access follow-up

Chromium `143.0.7499.4` verified the published app with isolated SQL Server databases. An Admin opened **Role access** and confirmed the Super Admin profile was read-only. A Viewer initially received HTTP 403 from Payments. The Admin granted billing, and the Viewer's existing session could open Payments. The billing navigation appeared after refresh. Removing operational costs also removed billing and restored HTTP 403. The screen fit a 390 px viewport.

The Super Admin was created with the bootstrap command and accessed the overview, maintenance predictions, Hangfire, and Role access. The API tests also verified stale permission edits, protected Super Admin accounts, and permission changes with an already-issued JWT. [First Super Admin setup](MODULES.md#first-super-admin)
