# FleetOS Web

FleetOS Web is an Angular 21 application for the existing FleetOS ASP.NET Core API. It uses standalone components, lazy-loaded routes, typed reactive forms, and the API's staff permissions.

## Run locally

Use Node.js 22.12 or a newer 22.x release and npm 11. Follow the [SDK setup](../../docs/MODULES.md#sdk-setup) and [FleetOS setup guide](../../docs/MODULES.md#first-administrator) to set up the .NET 10 API, SQL Server, Qdrant, and the first staff administrator. Start the API from the repository root.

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
- The API owns sign-in and role enforcement. The frontend restores sessions with `/api/auth/me` and sends the ASP.NET antiforgery request token on same-origin mutations. The session and antiforgery cookies are HTTP-only. Staff password setup and recovery use a one-time code issued by an administrator.
- Record lists use API pagination. The existing list contracts expose page number and page size, so the table's search, filters, and sorting operate on the current page. Report search covers the returned report. Billing reference pickers use API search where available.
- Document screens manage metadata and document locations. The API accepts a location string for each document. Monetary values are displayed in INR, following the fleet model's Indian tax and payment fields.
- Copilot requires the API's configured chat provider. Staff access and the background-jobs dashboard require the Admin role.

## Sign-in artwork

The [sign-in photograph](public/fleet-highway.webp) was made with the built-in ImageGen tool and encoded as WebP for the browser.

```text
Use case: photorealistic-natural. Asset type: portrait-oriented editorial photograph for a fleet operations sign-in screen. A modern unbranded dark blue freight tractor and trailer traveling on a quiet wet highway through hills at blue hour, seen from an elevated front three-quarter viewpoint. Cool slate blue surroundings, soft mist and distant terrain, subtle copper light on the horizon, believable pavement and vehicle proportions. Truck in lower middle, open dark sky and hills above. Restrained industrial editorial photography, vertical 4:5 composition. No text, logos, watermarks, diagrams, overlays, or collages.
```
