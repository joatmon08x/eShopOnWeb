# Strangler-fig plan: dependency upgrade for eShopOnWeb

This plan applies the [strangler fig](https://martinfowler.com/bliki/StranglerFigApplication.html) pattern to **upgrading the monolith’s dependencies**, not to extracting microservices. The living “tree” is today’s ASP.NET Core 8 / central package graph. The “vine” is a characterization harness plus project-level seams so we can grow a newer TFM and package set around the old one, cut traffic over incrementally, then remove `net8.0`.

There is no in-repo skill file for this pattern; the steps below are the Fowler pattern mapped onto this solution.

## Why not a big-bang bump

Pins today are centralized and tightly coupled:

| Pin | Location | Today |
|---|---|---|
| SDK | `global.json` | `8.0.x` (`rollForward: latestFeature`) |
| TFM | `Directory.Packages.props` `TargetFramework` | `net8.0` (csprojs inherit; they do not restate TFM) |
| ASP.NET / Identity / WASM | `AspNetVersion` | `8.0.2` |
| EF Core | `EntityFramworkCoreVersion` | `8.0.2` |
| JSON | `System.Text.Json` | `8.0.3` |
| JWT | `System.IdentityModel.Tokens.Jwt` | `7.3.1` |

`ManagePackageVersionsCentrally` is true. Changing `AspNetVersion` or `TargetFramework` in `Directory.Packages.props` upgrades **every** project at once. That is the opposite of a strangler: one graph, one cutover, all blast radius.

Other landmines if we bump everything together:

- `Microsoft.AspNetCore.Mvc` **2.2.0** still listed (incompatible with a modern TFM bump; treat as dead weight).
- `Ardalis.Specification*` **7.0.0** vs EF **8.0.2** already skewed; a TFM jump will force Specification 8+/9+.
- `AutoMapper.Extensions.Microsoft.DependencyInjection` **12.0.1** is a deprecated package; AM 13+ changed the DI story.
- `BlazorInputFile` **0.2.0** is obsolete vs `InputFile` in the framework.
- `Azure.Identity` **1.10.4** is a security-sensitive package; bump on its own seam, not as a side effect of TFM.
- Dockerfiles, `.github/workflows/dotnetcore.yml`, `.vscode/launch.json` (`net8.0` path), and README VERSIONS banner all assume 8.0.
- Existing tests never touch SQL Server or the Blazor `/admin` UI. A TFM/Identity/WASM bump can go green while the admin journey is broken.

## Seams in this monolith

Use **project boundaries** as the fig’s attachment points. Dependencies flow one way:

```
ApplicationCore  (domain + Ardalis + System.Text.Json)
       ^
Infrastructure   (EF Core, Identity EF, JWT)
       ^
   Web  ←── BlazorAdmin (WASM) ──→ PublicApi
              ^
         BlazorShared (DTOs / FluentValidation)
```

| Seam | What it owns | Upgrade independence |
|---|---|---|
| **A. Characterization (vine)** | New BDD acceptance suite wrapping HTTP + browser | No production package change. Must exist before any pin moves. |
| **B. ApplicationCore** | Basket/order rules, specs | Dual-target `net8.0;netX.0`; keep Ardalis on versions that still compile on both. |
| **C. Infrastructure** | EF + Identity stores | Last shared library to dual-target; EF major versions do not mix in one process. |
| **D. PublicApi** | JWT, Swashbuckle, catalog CRUD | Smallest **host**. First process allowed to run the new TFM in CI. |
| **E. Web (MVC storefront)** | Cookies, Identity UI, MediatR, Azure Key Vault | Second host. Keep on `net8.0` until PublicApi + BDD storefront stay green. |
| **F. BlazorAdmin + BlazorShared** | WASM, `Blazored.LocalStorage`, catalog admin UI | Own WASM runtime pack. Cut over with PublicApi, not with MVC. |

The strangler rule: **two living versions may exist at a seam; only one version exists inside a running process.** We never load two EF majors in Web.dll.

## Mechanism (how the vine grows)

1. **Do not change central `TargetFramework` / `AspNetVersion` until the last cutover.**
2. Introduce **per-project** `TargetFrameworks` (`net8.0;netX.0`) on libraries only, with `VersionOverride` on PackageReference where a package cannot dual-run.
3. Add a second CI job (or matrix) that builds/tests the **new** TFM for one host at a time: PublicApi first, Web later.
4. Keep `global.json` on `8.0.x` until the SDK needed for `netX.0` is required; then pin the new SDK with `rollForward` still feature-band limited.
5. Hosts switch TFM **one project at a time** by changing that csproj only, not Directory.Packages.props.
6. When every host is on the new TFM, collapse dual-targets, move pins back into `Directory.Packages.props`, delete `net8.0`.

Optional later (true service strangler, not required for the package upgrade): put a reverse proxy in front of Web and PublicApi so `/api` can move independently. This repo already splits those processes; Docker Compose is the existing edge.

## Phases

### Phase 0 — Characterization vine (other agent; blocking)

Add a **BDD (Gherkin)** end-to-end suite that records current behavior **before** any production dependency moves. This is the fig wrapping the tree.

Must cover (today’s product, not a redesign):

- Storefront: catalog listing, add to basket, login (`demouser@microsoft.com` / `Pass@word1`), checkout → success.
- Identity: anonymous orders redirect to login; profile update if still in the UI.
- Public API: authenticate; catalog list/get; admin-only create/delete (403 for demo user).
- Admin UI (`https://localhost:5001/admin` + PublicApi): list/create/edit catalog — **untested today**.

Constraints for that work:

- Gherkin `.feature` files as the source of truth (Reqnroll or equivalent on .NET 8).
- Prefer driving the **running apps** (Playwright against Web + PublicApi) over only `WebApplicationFactory`, so Identity UI, static assets, and WASM admin are real.
- Do not bump `AspNetVersion`, TFM, or production PackageVersion pins. Test-only packages are allowed.
- Keep using in-memory or the existing seed path unless SQL is required; do not introduce a container without asking.
- Wire `dotnet test` so CI can run the suite once it is green.

Existing `tests/FunctionalTests` stay as fast HTTP characterization; BDD E2E is the outer vine, not a rewrite of xUnit facts.

### Phase 1 — Dead weight and security leaves (low strangler cost)

Safe to do **after** Phase 0 is green, still on `net8.0`:

- Remove unused `Microsoft.AspNetCore.Mvc` 2.2.0 if no compile reference remains.
- Replace `BlazorInputFile` with framework `InputFile` behind the BlazorAdmin seam (UI tests must exist first).
- Bump `Azure.Identity` on Web only (`VersionOverride`) if advisory requires it — isolated from TFM.

Each change: run unit + integration + functional + BDD. Revert the leaf if the vine browns.

### Phase 2 — Dual-target ApplicationCore

- `TargetFrameworks` = `net8.0;netX.0` on ApplicationCore only.
- Ardalis.GuardClauses / Result / Specification: upgrade only if both TFMs compile; otherwise VersionOverride per TFM via `Condition="'$(TargetFramework)'=='...'"` .
- Unit tests: add a TFM matrix or a second test csproj for the new TFM.
- Hosts stay `net8.0` and keep compiling against the `net8.0` TFM of the library.

### Phase 3 — Strangle PublicApi (first host)

PublicApi is the smaller host and already has HTTP tests.

1. Dual-target Infrastructure only as far as PublicApi needs (EF + Identity packages aligned to `netX.0` **for that TFM**).
2. PublicApi csproj: `netX.0` while Web remains `net8.0`. Central props stay 8 until both hosts move.
3. New SDK in CI **in addition to** 8.0.x (matrix), not a replacement.
4. BDD: API features + admin WASM (PublicApi is the backend). Storefront BDD still hits Web on 8.

If BlazorAdmin cannot talk to a newer PublicApi (JWT / shared DTOs), keep PublicApi on 8 and dual-target **BlazorShared** first.

### Phase 4 — Strangle Web (second host)

- Web csproj → `netX.0` after PublicApi + storefront BDD stay green on the new API.
- Identity UI, cookie auth, MediatR, LibMan remain in this slice.
- Dockerfiles: add/replace `FROM mcr.microsoft.com/dotnet/aspnet:X` **per service**, so `eshoppublicapi` can ship newer than `eshopwebmvc` during the overlap.
- `launch.json` program path: only change when that host’s TFM changes.

### Phase 5 — Collapse the fig

- All projects `netX.0` only.
- Move `TargetFramework`, `AspNetVersion`, EF, JSON pins back to `Directory.Packages.props`.
- `global.json` SDK band = X.0.x.
- CI single job again.
- Delete `net8.0` targets, old Docker tags, README VERSIONS 8.0 banner.
- Retire any VersionOverride.

## What we will not do in one PR

- Change `Directory.Packages.props` `TargetFramework` / `AspNetVersion` as the first commit.
- Upgrade AutoMapper, Specification, Swashbuckle, and the TFM in the same PR.
- Drop in-memory tests in favor of SQL as a prerequisite (optional later; not the vine).
- Extract catalog or basket into a new service just to upgrade packages.

## Success signals

| Gate | Signal |
|---|---|
| Vine in place | Gherkin features green in CI against un-upgraded main |
| Leaf upgrade | One production pin or dead package; full test + BDD green |
| First host | PublicApi on new TFM; Web still net8.0; API + admin BDD green |
| Second host | Web on new TFM; storefront BDD green |
| Collapse | Single TFM/SDK pin; no dual-target; Docker/CI/README match |

## Relationship to the BDD agent

A **separate Cloud Agent** owns Phase 0 only: create the Gherkin E2E suite and PR it. This plan’s later phases must not start until that suite is merged or at least running on a branch we can point CI at.
