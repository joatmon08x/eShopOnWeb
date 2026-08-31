# AcceptanceTests — Phase 0 characterization vine (BDD)

Gherkin (Reqnroll) suite that locks **today’s** eShopOnWeb behavior before any strangler-fig TFM / package cutover. See `docs/strangler-dependency-upgrade.md` on branch `cursor/strangler-upgrade-plan-42e4`.

## What it covers

| Feature | Surface | Mechanism |
|---|---|---|
| `Features/Catalog.feature` | Web MVC | `WebApplicationFactory` + HTTP |
| `Features/Basket.feature` | Web MVC | add / qty / empty / anon checkout → login |
| `Features/Auth.feature` | Web Identity | demouser success + bad password |
| `Features/Checkout.feature` | Web MVC | add → login → pay → “Thanks for your Order!” |
| `Features/Orders.feature` | Web MVC | anonymous `/order/my-orders` → login |
| `Features/PublicApi.feature` | PublicApi | authenticate, catalog GET, create 403/201 |
| `Features/Admin.feature` | Admin | API token list (@ci); Blazor `/admin` marked `@ignore` |

Existing `FunctionalTests` / `PublicApiIntegrationTests` are **not** replaced; this suite re-expresses journeys as Given/When/Then.

## Prerequisites

- .NET 8 SDK (`global.json` → `8.0.x`)
- No Docker / SQL required: tests force **in-memory EF**
  - Web: swaps `DbContextOptions` (same pattern as `FunctionalTests`)
  - PublicApi: `UseOnlyInMemoryDatabase=true` via `appsettings.test.json` + factory config

Demo users (seeded):

- `demouser@microsoft.com` / `Pass@word1`
- `admin@microsoft.com` / `Pass@word1`

## Run locally

From repo root:

```bash
dotnet test ./tests/AcceptanceTests/AcceptanceTests.csproj --configuration Release
```

Or via the solution (CI path):

```bash
dotnet test ./eShopOnWeb.sln --configuration Release --filter "FullyQualifiedName~AcceptanceTests"
```

Tags:

- `@ci` — intended for default CI (HTTP / in-process hosts)
- `@ignore` / `@browser` — Blazor admin UI; skipped until Playwright + live Web+PublicApi

Filter to CI smoke only:

```bash
dotnet test ./tests/AcceptanceTests/AcceptanceTests.csproj --filter "Category=ci|Trait=ci"
```

Reqnroll maps feature tags onto xUnit traits; if tag filtering differs in your runner, run the whole project (ignored scenarios are skipped by `@ignore`).

## Optional: live processes + browser

Storefront launch:

```bash
cd src/Web && dotnet run --launch-profile Web
# https://localhost:5001  (HTTP :5000 redirects)
```

PublicApi:

```bash
cd src/PublicApi && dotnet run
# https://localhost:5099
```

Admin Blazor WASM (`/admin`) needs **both**. Prefer `UseOnlyInMemoryDatabase=true` in config when exercising admin without SQL.

Browser automation for `/admin` is **not** wired yet (scenario `@ignore`). API admin authorization **is** covered.

## CI notes

- Project is in `eShopOnWeb.sln` (and `Everything.sln`), so `.github/workflows/dotnetcore.yml` (`dotnet test ./eShopOnWeb.sln`) picks it up.
- Assembly disables xUnit parallelization (`CollectionBehavior`) because hosts share in-memory stores (same rationale as FunctionalTests `[Collection("Sequential")]`).
- Do **not** bump production `TargetFramework` / `AspNetVersion` pins for this suite. Only test packages (`Reqnroll*`) were added; this project VersionOverrides xunit to satisfy Reqnroll.

## Design choices

- Prefer in-process `WebApplicationFactory` over Docker SQL so CI stays fast and deterministic.
- Gherkin is the source of truth for Phase 0 characterization; step defs mirror proven FunctionalTests / PublicApiIntegrationTests HTTP flows.
- Admin WASM UI left `@ignore` with a comment rather than a flaky browser test.
