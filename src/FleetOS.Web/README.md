# FleetOS Web

FleetOS Web is an Angular 21 application for the existing FleetOS ASP.NET Core API. It uses standalone components, lazy-loaded routes, typed reactive forms, and the API's staff permissions.

## Run locally

Use Node.js 22.12 or a newer 22.x release and npm 11. Set up the .NET 10 SDK, SQL Server fleet and jobs databases, and a staff administrator. Qdrant is needed for vector storage and retrieval. Start the API from the repository root. [SDK setup](../../docs/MODULES.md#sdk-setup) · [Jobs database setup](../../docs/MODULES.md#background-jobs-setup) · [Staff setup](../../docs/MODULES.md#first-administrator)

```powershell
dotnet run --project src/FleetOS.API --launch-profile https
```

In a second terminal, start the frontend.

```powershell
cd src/FleetOS.Web
npm ci
npm start
```

Open [https://localhost:4200](https://localhost:4200). The Angular development server proxies `/api` and `/hangfire` to the API's HTTPS launch profile on port 7091. HTTPS on the frontend origin is required by the secure session cookies.

## Build and publish

From this directory, run the production build and frontend tests.

```powershell
npm ci
npm test
npm run build
```

From the repository root, run the API integration tests and optionally publish the Angular build with the API.

```powershell
dotnet test FleetOS.sln
dotnet publish src/FleetOS.API -c Release -p:IncludeFleetOsWeb=true
```

The publish target copies `dist/fleetos-web/browser` into the API's published `wwwroot`. Serve the result over HTTPS. ASP.NET Core serves the Angular entry point for browser routes and handles API and Hangfire routes directly.

## Design system

[src/styles.scss](src/styles.scss) loads the shared SCSS. Angular Material and Tailwind use FleetOS semantic CSS properties for the same colours, typography, and control styles.

| File | Responsibility |
| --- | --- |
| [src/styles/_tokens.scss](src/styles/_tokens.scss) | Light and dark colour palettes, status and chart colours, type scale, spacing, radii, motion, and layout dimensions |
| [src/styles/_typography.scss](src/styles/_typography.scss) | Local Inter, Manrope, and Material Symbols font declarations |
| [src/styles/_theme.scss](src/styles/_theme.scss) | Angular Material system and component overrides for controls, chips, dialogs, and notifications |
| [src/styles/_breakpoints.scss](src/styles/_breakpoints.scss) | Shared Sass layout breakpoints and the source for the tablet and desktop thresholds read by CDK |
| [src/styles/tailwind.css](src/styles/tailwind.css) | Tailwind 4 theme aliases and layout utilities. The shared SCSS supplies base styles. |
| [src/styles/_base.scss](src/styles/_base.scss), [src/styles/_components.scss](src/styles/_components.scss), [src/styles/_features.scss](src/styles/_features.scss), and [src/styles/_layout.scss](src/styles/_layout.scss) | Document defaults, common controls, shared feature styles, and brand styles |

### Change colours, themes, or breakpoints

Edit a role in `$light` and `$dark` in `_tokens.scss`. Update `primary`, `primary-hover`, `primary-light`, and `on-primary` together for links, primary actions, and the first chart series. Adjust `accent` and `on-accent` for the brand mark and navigation highlight. The Material theme and Tailwind utilities such as `bg-brand` and `text-brand` read the corresponding CSS properties.

System, Light, and Dark are available from the theme control. [ThemeService](src/app/core/theme.ts) saves the preference in browser storage under `fleetos-theme` and sets `data-theme` on the document root. System follows the device colour scheme. Material overlays inherit the active theme from the same root.

The responsive shell uses tablet and desktop thresholds at `48rem` and `64rem`. Set these in `_breakpoints.scss` and keep the corresponding Tailwind `md` and `lg` thresholds aligned when changing them. Use the shared layout service when a component needs to change behavior with the viewport.

### Shared UI building blocks

| Component | Where to reuse it |
| --- | --- |
| `PageHeader`, `State`, `Loading`, `Badge` | Page title and actions, empty and error states, loading placeholders, and status labels |
| `Modal`, `Notifications` | Confirmation and editing dialogs, and feedback from completed or failed actions |
| `Table`, `Pagination` | Material tables on larger screens, stacked records on phones, and paging backed by the same data source |
| `RecordForm`, `ReferencePicker` | Catalog-driven record editors and paged references with shared validation and labels |
| `ThemeControl`, `Shell` | Theme selection, permission-based navigation, and account controls |
| `MetricCard`, `FinanceTrend`, `Distribution` | Summary metrics, financial trends, and status charts backed by API data |

## Manual UI validation

Use the [FleetOS UI test cases](docs/UI_VALIDATION.md) to verify the redesign against a development workspace. The checklist covers permissions, responsive layouts, themes, keyboard access, and supported fleet workflows.

## API behavior

- The API owns sign-in and role enforcement. Angular sends an in-memory JWT with protected API requests. It restores through the configured refresh URL and reads roles from `/api/auth/me`. Cookie-based authentication requests include the ASP.NET antiforgery request token. The refresh and antiforgery cookies are HTTP-only. Staff password setup and recovery use a one-time code issued by an administrator. See [session configuration](../../docs/MODULES.md#session-settings).
- Record lists use API pagination. The Vehicles register searches and filters by type across all pages. Search and filters on other record lists operate on the current page. Report search covers the returned report. Vehicle and billing reference pickers use API search.
- Document screens manage metadata and document locations. The API accepts a location string for each document. Monetary values are displayed in INR, following the fleet model's Indian tax and payment fields.
- Copilot requires the API's configured chat provider. Admin and Super Admin can manage staff and permissions from the Administration menu. [Role access and Super Admin setup](../../docs/MODULES.md#staff-authentication)

## Sign-in artwork

The [sign-in photograph](public/mixed-fleet-depot.webp) was made with the built-in ImageGen tool and encoded as WebP for the browser.

```text
Use case: photorealistic-natural. Asset type: portrait editorial photograph for the right half of a fleet management sign-in page. A modern mixed vehicle fleet parked diagonally in a well-kept depot at dusk: an unbranded compact white service van clearly prominent in the middle, a dark practical pickup nearby, a light shuttle bus behind, and a freight tractor further in the background. Realistic proportions and a believable paved industrial setting. Deep slate and evergreen shadows, natural blue-hour lighting with restrained copper sunset highlights, clear lower foreground on wet pavement for a separate interface headline, no people, text, logos, and watermarks. Vertical 4:5 crop with balanced spacing.
```
