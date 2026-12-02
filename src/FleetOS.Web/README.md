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

## Theme and API behavior

- Global colours, typography, spacing, breakpoints, and chart colours live in [src/styles/_tokens.scss](src/styles/_tokens.scss). Shared controls and feature layouts use those tokens. The UI fonts and sign-in artwork are bundled locally.
- The API owns sign-in and role enforcement. Angular sends an in-memory JWT with protected API requests. It restores through the configured refresh URL and reads roles from `/api/auth/me`. Cookie-based authentication requests include the ASP.NET antiforgery request token. The refresh and antiforgery cookies are HTTP-only. Staff password setup and recovery use a one-time code issued by an administrator. See [session configuration](../../docs/MODULES.md#session-settings).
- Record lists use API pagination. The Vehicles register searches and filters by type across all pages. Search and filters on other record lists operate on the current page. Report search covers the returned report. Vehicle and billing reference pickers use API search.
- Document screens manage metadata and document locations. The API accepts a location string for each document. Monetary values are displayed in INR, following the fleet model's Indian tax and payment fields.
- Copilot requires the API's configured chat provider. Admin and Super Admin can manage staff and permissions from the Administration menu. [Role access and Super Admin setup](../../docs/MODULES.md#staff-authentication)

## Sign-in artwork

The [sign-in photograph](public/mixed-fleet-depot.webp) was made with the built-in ImageGen tool and encoded as WebP for the browser.

```text
Use case: photorealistic-natural. Asset type: portrait editorial photograph for the right half of a fleet management sign-in page. A modern mixed vehicle fleet parked diagonally in a well-kept depot at dusk: an unbranded compact white service van clearly prominent in the middle, a dark practical pickup nearby, a light shuttle bus behind, and a freight tractor further in the background. Realistic proportions and a believable paved industrial setting. Deep slate and evergreen shadows, natural blue-hour lighting with restrained copper sunset highlights, clear lower foreground on wet pavement for a separate interface headline, no people, text, logos, and watermarks. Vertical 4:5 crop with balanced spacing.
```
