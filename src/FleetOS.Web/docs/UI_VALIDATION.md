# FleetOS manual UI test cases

## Validation results

The December 3, 2026 run used the local development API and seeded data.

| Check | Result |
| --- | --- |
| Angular production build | Passed without build warnings. Initial assets totalled 378.56 kB, with 101.53 kB estimated transfer size. |
| Frontend tests | 11 passed across session, pagination, and theme suites. |
| Chrome layout | 2,016 checks across 84 screens, 12 viewport widths, and both themes. The run included all 18 record lists, all 18 creation screens, 32 sample detail and edit screens, and all seven reports. |
| Edge layout | 54 checks across nine representative screens at 320, 768, and 1440 CSS px in both themes. |
| Browser interactions | Signed in against the API, navigated the mobile drawer, changed page and page size, retained paginator focus, reloaded with the saved theme, and opened and dismissed the staff dialog. Chrome also verified mobile calendar and reference-picker dismissal. Edge verified desktop sidebar collapse and mobile sign-out. |

The viewport runs used desktop browser emulation. Native iOS Safari, native Android Chrome, Firefox, and screen-reader checks still need dedicated environments. The browser smoke tests used read-only record workflows and reviewed form behavior through dismissal. The save, status transition, delete, role-change, and live Copilot cases below are available for execution with disposable test data and a configured provider.

Representative screenshots are available in the local `dist/ui-preview` directory.

## Manual cases

Run these cases against a development API and database. Use disposable records for saves, status changes, invitations, and deletes. Prepare a Super Admin, a read-only operations profile, and a profile with billing access. For paging, choose a list with at least 20 records. If the database has more records, use its actual total in the expected range.

## Viewport and browser matrix

Check each screen family at **320, 360, 375, 390, 430, 640, 768, 1024, 1280, 1440, 1920, and 2560 CSS px** in Light and Dark. Include Chrome and Edge on desktop, Firefox, Android Chrome, and iOS Safari when available. Record the actual browser engine and device, and identify desktop emulation separately from native device runs. At a narrow viewport, repeat a form, table, drawer, and modal in landscape and with the on-screen keyboard open where available.

At each size, confirm the page title, actions, main content, and footer fit the viewport without page-level horizontal scrolling or overlap. Confirm narrow lists show stacked records, medium layouts keep priority columns, and larger screens show full tables. Open the drawer, a select, and a dialog in both themes. Capture representative sign-in, Overview, and record screens on mobile, tablet, and desktop. Record the route, width, browser, theme, role, outcome, and evidence for any failures.

| Case | Steps | Expected behavior |
| --- | --- | --- |
| AUTH-01 Sign-in | Open a protected route while signed out. Submit empty fields, try an incorrect password, toggle password visibility, then sign in with an authorized test account. Reload and sign out from the account menu. | Required fields and sign-in errors are clear. The password toggle keeps the entered value. Successful sign-in returns to the allowed route. Reload restores a valid session. Signing out protects the route again. |
| AUTH-02 Staff password setup | Open password setup with a test account and a valid administrator-issued code. Try an invalid code or password, then finish with valid input. | Errors identify the failed step. A successful setup offers a sign-in link, and the new password works. |
| AUTH-03 Permissions | Compare Super Admin, read-only operations, and billing profiles. Open a protected route directly under a restricted profile. Review dashboard sections, tabs, and write actions. | Each profile sees the navigation, data, and actions it is entitled to use. A direct request to a restricted route lands on Access denied. |
| AUTH-04 Session expiry | In a test configuration with a short session duration, allow the session to expire and revisit a protected screen. | FleetOS asks for sign-in and shows the appropriate session state. |
| UI-01 Navigation | Collapse and expand the desktop rail. At tablet width, verify the compact rail and keyboard-accessible link labels. On mobile, open the drawer, select a route, then reopen it and dismiss with Escape and the close button. | Breadcrumbs and active links follow the route. The mobile drawer closes after navigation or dismissal. Focus lands on the destination content after navigation and returns to the trigger after dismissal. |
| UI-02 Appearance | Select Light, Dark, and System from the toolbar and Account settings. Reload after each choice. With System selected, change the device appearance. | The theme persists across reloads and follows the device in System mode. Menus, form fields, dialogs, charts, status chips, and notifications follow the active theme. |
| UI-03 Overview and reports | Review Overview, maintenance predictions, and all seven reports. Switch role and resize the screen. Compare chart labels, values, and colours against report rows. | Cards and charts use API data and remain readable. Periods, units, status legends, and related values stay consistent. Permission-gated sections and links follow the active profile. |
| UI-04 Empty, loading, and error states | Open a record list or report with an empty result. Throttle a read request. Block a data request in browser developer tools, then unblock and use the displayed retry action where available. | The UI distinguishes empty results, pending data, and failure. Loading has an accessible label, retry recovers after the request becomes available, and the surrounding layout stays usable. |
| UI-05 Keyboard and assistive technology | Navigate sign-in, the shell, filters, a desktop table, a mobile list, a select, and a dialog with Tab, Shift+Tab, arrows, Enter, and Escape as applicable. Test browser zoom and a screen reader on a representative screen. | Focus stays visible and follows the reading order. Controls and buttons have clear names, field errors are announced, row links remain reachable, dialogs trap and restore focus, and status meaning is available as text. |
| UI-06 Reduced motion | Enable the operating system’s reduced-motion preference and reopen a screen with a loading indicator, drawer, or menu. | Motion is reduced while transitions and loading states remain understandable. |
| DATA-01 Shared record lists | Open the lists for Vehicles, Assignments, Odometer readings, Vehicle documents, Drivers, Driver documents, Trips, Fuel entries, Trip expenses, Service history, Breakdowns, Customers, Routes, Invoices, Payments, Allocations, Loans, and EMI installments. Use one applicable filter or search term, sort a visible column, and open a record at both desktop and mobile widths. | Results follow the selected filter and sort. Mobile cards link to details and expose the applicable row actions. Sorting applies to the current page. The Vehicles register searches and filters vehicle type across pages. Other lists search the current page. |
| DATA-02 Pagination regression | With 20 records and Rows set to 10, move forward and backward. On the second page, change Rows to 20. Change it back to 10. Repeat on the Maintenance predictions card if it contains sufficient rows. | The range advances from `1–10 of 20` to `11–20 of 20` and returns. Changing the size returns to the first page and shows `1–20 of 20` with Rows set to 20 after loading. The next arrow is disabled at the end. |
| DATA-03 Forms and cancellation | On a disposable record, submit invalid input, correct it, save once, reopen for editing, then change a field and navigate away. Cancel a destructive confirmation, then confirm it on a record prepared for deletion. | Inline validation identifies the affected fields. Saving blocks duplicate submissions and updates the displayed record. The unsaved-changes prompt preserves the form if the user stays. Cancellation preserves the record and a confirmed permitted delete removes it. |
| DATA-04 Reference and date fields | Open a vehicle or trip lookup and search across more than one page. Select and clear a reference where optional. Choose a date on mobile and reopen the saved record. | The chosen reference label and value stay paired. Clearing an optional reference removes the value. The calendar fits the viewport and the saved date matches the selected calendar day. |

## Module workflow cases

Use a profile that has the relevant write permission for each case. On the first pass, cancel each displayed confirmation or editor. Then complete the operation with disposable data and verify the result on the detail and list screens. Repeat one list-to-detail-to-editor flow per module on a phone-sized screen.

| Area | Exercise | Expected behavior |
| --- | --- | --- |
| Fleet and drivers | Add or edit a vehicle and a driver. Assign an available driver and check dates, odometer readings, and document metadata. | References display meaningful labels, dates survive a reload, and supported changes appear in the related records. |
| Trips and entries | Create a planned test trip using existing vehicle, driver, customer, and route records. Start it and complete it with valid details. On a separate eligible trip, cancel it. From trip details, open Fuel entries and Trip expenses and save one permitted entry. | Trip actions match the current trip state. Status and related entries update after a save. Linked lists retain the selected trip context until cleared. |
| Maintenance | Record service and a breakdown for a test vehicle, check the linked details, and review Maintenance predictions with a permitted account. | Records are saved against the intended vehicle. Links, dates, and status remain readable at mobile width. |
| Customers and routes | Create a customer and route, edit them, then try selecting them while creating a test trip. | The updated names are visible in lists, details, and lookups. |
| Billing and finance | Create an eligible invoice and payment, allocate a valid amount, and check related totals. Review a loan and use Record payment on an eligible EMI installment. | The billing references and INR amounts display correctly. Balances and statuses reflect the accepted operations. A restricted account cannot perform them. |
| Staff and roles | As Super Admin, invite a disposable staff account, review its setup details, edit its access, and issue a code. Review role grants and save a change to a disposable test configuration, then restore it. | Invitation and confirmation dialogs fit mobile screens, setup details remain copyable, and saved grants determine the menus and routes available to that role. |
| Copilot and account | With a configured Copilot provider and the required permission, send an ordinary fleet question. Review profile and appearance settings and open the password setup link. | The composer indicates a pending response and presents a reply or a clear error. Account settings display the current profile and retain the theme preference. |

## File inventory

<details>
<summary>Modified files (43)</summary>

- [`README.md`](../README.md)
- [`angular.json`](../angular.json)
- [`package-lock.json`](../package-lock.json)
- [`package.json`](../package.json)
- [`src/app/app.config.ts`](../src/app/app.config.ts)
- [`src/app/app.ts`](../src/app/app.ts)
- [`src/app/auth/auth-page.html`](../src/app/auth/auth-page.html)
- [`src/app/auth/auth-page.ts`](../src/app/auth/auth-page.ts)
- [`src/app/core/load-state.ts`](../src/app/core/load-state.ts)
- [`src/app/features/account/account.ts`](../src/app/features/account/account.ts)
- [`src/app/features/copilot/copilot.ts`](../src/app/features/copilot/copilot.ts)
- [`src/app/features/dashboard/dashboard.html`](../src/app/features/dashboard/dashboard.html)
- [`src/app/features/dashboard/dashboard.ts`](../src/app/features/dashboard/dashboard.ts)
- [`src/app/features/dashboard/maintenance-predictions.ts`](../src/app/features/dashboard/maintenance-predictions.ts)
- [`src/app/features/records/record-detail.html`](../src/app/features/records/record-detail.html)
- [`src/app/features/records/record-detail.ts`](../src/app/features/records/record-detail.ts)
- [`src/app/features/records/record-editor.html`](../src/app/features/records/record-editor.html)
- [`src/app/features/records/record-editor.ts`](../src/app/features/records/record-editor.ts)
- [`src/app/features/records/record-form.html`](../src/app/features/records/record-form.html)
- [`src/app/features/records/record-form.ts`](../src/app/features/records/record-form.ts)
- [`src/app/features/records/record-list.html`](../src/app/features/records/record-list.html)
- [`src/app/features/records/record-list.ts`](../src/app/features/records/record-list.ts)
- [`src/app/features/records/reference-picker.html`](../src/app/features/records/reference-picker.html)
- [`src/app/features/records/reference-picker.ts`](../src/app/features/records/reference-picker.ts)
- [`src/app/features/reports/reports.html`](../src/app/features/reports/reports.html)
- [`src/app/features/reports/reports.ts`](../src/app/features/reports/reports.ts)
- [`src/app/features/staff/role-access.html`](../src/app/features/staff/role-access.html)
- [`src/app/features/staff/role-access.ts`](../src/app/features/staff/role-access.ts)
- [`src/app/features/staff/staff.html`](../src/app/features/staff/staff.html)
- [`src/app/features/staff/staff.ts`](../src/app/features/staff/staff.ts)
- [`src/app/layouts/shell.html`](../src/app/layouts/shell.html)
- [`src/app/layouts/shell.ts`](../src/app/layouts/shell.ts)
- [`src/app/shared/error-page.ts`](../src/app/shared/error-page.ts)
- [`src/app/shared/table.html`](../src/app/shared/table.html)
- [`src/app/shared/table.ts`](../src/app/shared/table.ts)
- [`src/app/shared/ui.ts`](../src/app/shared/ui.ts)
- [`src/index.html`](../src/index.html)
- [`src/styles.scss`](../src/styles.scss)
- [`src/styles/_base.scss`](../src/styles/_base.scss)
- [`src/styles/_components.scss`](../src/styles/_components.scss)
- [`src/styles/_features.scss`](../src/styles/_features.scss)
- [`src/styles/_layout.scss`](../src/styles/_layout.scss)
- [`src/styles/_tokens.scss`](../src/styles/_tokens.scss)

</details>

<details>
<summary>Added files (17)</summary>

- [`.postcssrc.json`](../.postcssrc.json)
- [`docs/UI_VALIDATION.md`](../docs/UI_VALIDATION.md)
- [`public/material-symbols-LICENSE.txt`](../public/material-symbols-LICENSE.txt)
- [`public/material-symbols-fleet.woff2`](../public/material-symbols-fleet.woff2)
- [`src/app/auth/auth-page.scss`](../src/app/auth/auth-page.scss)
- [`src/app/core/theme.spec.ts`](../src/app/core/theme.spec.ts)
- [`src/app/core/theme.ts`](../src/app/core/theme.ts)
- [`src/app/layouts/responsive-layout.ts`](../src/app/layouts/responsive-layout.ts)
- [`src/app/layouts/shell.scss`](../src/app/layouts/shell.scss)
- [`src/app/layouts/theme-control.ts`](../src/app/layouts/theme-control.ts)
- [`src/app/shared/finance-trend.ts`](../src/app/shared/finance-trend.ts)
- [`src/app/shared/table.scss`](../src/app/shared/table.scss)
- [`src/app/shared/table.spec.ts`](../src/app/shared/table.spec.ts)
- [`src/styles/_breakpoints.scss`](../src/styles/_breakpoints.scss)
- [`src/styles/_theme.scss`](../src/styles/_theme.scss)
- [`src/styles/_typography.scss`](../src/styles/_typography.scss)
- [`src/styles/tailwind.css`](../src/styles/tailwind.css)

</details>
