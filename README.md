# Al-Khidmat Pharmacy Simulation Suite (SimApp)

A standalone .NET 10 Blazor WebAssembly application for the Al-Khidmat Pharmacy queue analysis, queue calculator, and discrete-event simulator. All calculations and interactive features run in the browser; the published app is static and has no ASP.NET Core runtime dependency.

## Requirements and local development

Install the .NET 10 SDK, then run these commands from this directory:

```bash
dotnet restore
dotnet run
```

Open the local URL printed by the Blazor WebAssembly development server. To build the production static site:

```bash
dotnet publish SimApp.csproj --configuration Release
```

The deployable site is written to `bin/Release/net10.0/publish/wwwroot`. The app uses root-relative routes and is intended to be hosted at the domain root.

## Modules

- `/` — cover page with the three module links and supplied pharmacy image.
- `/pharmacy` — Al-Khidmat Pharmacy observations, counter summaries, distribution-test summary, and filterable raw records.
- `/calculator` — queue calculator (M/M/c, M/G/c, G/G/c).
- `/simulator` — discrete-event simulator with charts, Gantt chart, and reports.
- `/credits` — project contributors.

The Cloudflare Pages SPA fallback in `wwwroot/_redirects` sends direct visits and refreshes on these routes to the app entry page.

## Cloudflare Pages deployment

The repository includes `wrangler.toml` with the Pages project name and publish directory. Build with the .NET 10 SDK, then create a Pages project once and upload the publish directory using Wrangler (Node.js/npm required for the Wrangler CLI):

```bash
dotnet publish SimApp.csproj --configuration Release
npx wrangler pages project create alkhidmat-simapp
npx wrangler pages deploy ./bin/Release/net10.0/publish/wwwroot --project-name=alkhidmat-simapp
```

For subsequent releases, repeat `dotnet publish` and the `wrangler pages deploy` command. Alternatively, configure a Cloudflare Pages Git integration with build command `dotnet publish SimApp.csproj --configuration Release` and output directory `bin/Release/net10.0/publish/wwwroot`; ensure the build environment has the .NET 10 SDK installed. No server runtime is needed to serve the published files.

## Optional Docker preview

Docker files are retained for local static-site preview, not as the primary deployment. They build the same WebAssembly static output and serve it with Nginx:

```bash
docker compose up --build
```

Then open `http://localhost:8081`.

## Pharmacy data

The static dataset remains in `wwwroot/data/pharmacy-observations.json`. It contains 134 records: 54 for Counter 1, 51 for Counter 2, and 29 for Counter 3, over four observation days. Elapsed times are in minutes and preserve the counter assignments in the workbook.

The arrival goodness-of-fit figures shown in the Pharmacy module are transcribed from Sheet2: n=134 interarrival observations, mean=5.619402985 minutes, chi-square=2.267331789, df=2, and 5% critical value=5.991464547. The module reports the workbook's decision while noting that failure to reject is not proof of a Poisson process.

The source workbook records arrivals separately by counter. Therefore, the Pharmacy module reports descriptive observed performance and does not silently re-route customers into a pooled common queue or present those descriptive statistics as theoretical M/M/3 estimates. The empirical service observations are preserved rather than assuming exponential service times.

The calculator model and simulator logic remain in the same project and namespace. Build artifacts and Visual Studio cache folders are excluded.
