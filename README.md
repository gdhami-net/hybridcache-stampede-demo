# hybridcache-stampede-demo

Companion repo for the post **"The cache stampede you haven't met
yet"** ([gdhami.net](https://gdhami.net) — link added when the post
is live).

Two endpoints, same ~1 s lookup, and a shared counter of database
calls:

| Endpoint | Cold-key burst of 50 parallel requests |
|---|---|
| `/classic` (IMemoryCache) | counter hits 50 — the stampede |
| `/hybrid` (HybridCache) | counter stays at 1 — single flight |

## Reproduce it

```bash
dotnet run
# burst 50 parallel requests (PowerShell):
1..50 | ForEach-Object -Parallel { irm http://localhost:5000/classic } | Select-Object -Last 1
1..50 | ForEach-Object -Parallel { irm http://localhost:5000/hybrid } | Select-Object -Last 1
```

Requires .NET 10 SDK. MIT license.
