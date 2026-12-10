# Al-Khidmat Pharmacy Simulation Suite (SimApp)

A single .NET 8 / Blazor Server application combining the supplied Queue Simulator and Queue Calculator with a static-data Al-Khidmat Pharmacy queue-analysis module.

## Run locally

1. Install the .NET 8 SDK.
2. Open a terminal in this folder.
3. Run:

   ```bash
   dotnet restore
   dotnet run
   ```
4. Open the local URL printed by ASP.NET Core.

## Modules

- `/` — cover page with the three module links and supplied pharmacy image.
- `/pharmacy` — Al-Khidmat Pharmacy observations from `Chi-square.xlsx`, with counter summaries, a distribution-test summary, and filterable raw records.
- `/calculator` — original QueueApp calculator (M/M/c, M/G/c, G/G/c).
- `/simulator` — original SimApp discrete-event simulator.

## Pharmacy data

The static dataset is stored in `wwwroot/data/pharmacy-observations.json` and was transcribed from Sheet1 of the supplied workbook. It contains 134 records: 54 for Counter 1, 51 for Counter 2, and 29 for Counter 3, over four observation days. Elapsed times are in minutes and preserve the counter assignments in the workbook.

The arrival goodness-of-fit figures shown in the Pharmacy module are transcribed from Sheet2: n=134 interarrival observations, mean=5.619402985 minutes, chi-square=2.267331789, df=2, and 5% critical value=5.991464547. The module reports the workbook's decision while noting that failure to reject is not proof of a Poisson process.

The source workbook records arrivals separately by counter. Therefore, the Pharmacy module reports descriptive observed performance and does not silently re-route customers into a pooled common queue or present those descriptive statistics as theoretical M/M/3 estimates. The empirical service observations are preserved rather than assuming exponential service times.

## Notes

- Both original applications' .NET 8 / Blazor Server stack is retained.
- The calculator model and simulator logic are carried into the same project and namespace.
- Build artifacts and Visual Studio cache folders from the source ZIPs are excluded.
