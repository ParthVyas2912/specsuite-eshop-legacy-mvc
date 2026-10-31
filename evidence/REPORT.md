# SpecSuite modernization of eShopLegacyMVC: results

**Date:** 2026-10-31
**Run on:** SpecSuite deployed in the MCAPS subscription (Azure Container Apps Job `specsuite-eshop-mvc`, rg `rg-demo`), using the deployed image's CLIs and Azure OpenAI gpt-5.4
**Source:** `legacy/` = eShopModernizing/eShopLegacyMVC (ASP.NET MVC 5 + Web API 2, EF6, SQL Server, .NET Framework 4.7.2)

Ground rule: **no generated code was hand-edited.** The operator (me) changed only runner, environment and configuration inputs; each one is listed below.

## TL;DR

| | Legacy | Modernized (SpecSmith output) |
|---|---|---|
| Stack | .NET Fx 4.7.2, MVC 5, Web API 2, EF6, Autofac, SQL Server LocalDB | .NET 8, ASP.NET Core MVC, EF Core + SQLite, built-in DI |
| Build | ✅ MSBuild 0 errors (GitHub Actions windows, runs 41169087775 and 41240093461 on final main) | ✅ `dotnet build` 0 errors, 0 warnings (in the SpecSuite container, locally and in CI) |
| Tests | n/a (none in source) | ✅ 11/11 generated xUnit tests pass |
| Starts and serves | ✅ IIS Express | ✅ Kestrel, `/health` 200 |
| Black-box behaviour probe | **23/23** | **7/17** on comparable cases (details below) |
| SpecSmith self-assessment | — | `working-unverified`: "runnable clean checkpoint delivered, implementation/source-parity obligations remain unverified" |

**Bottom line:** SpecSuite took the 3-tier legacy app and, **with no human code edits**, produced a clean, compiling, tested, running ASP.NET Core 8 MVC + EF Core app. It covers the same feature areas: catalog list, paging, details, create/edit/delete, picture delivery, brand API, file export, and the `/api` controller. It is **not behaviour-identical**. SpecSmith invented its own seed data, put the Web API under `/webapi/*` instead of `/api/*`, and rendered bare views with no layout or CSS. Getting there took **5 SpecSmith attempts and about 15.5 hours of wall clock**, plus several operator workarounds for SpecSuite bugs (listed below). For demos, present it as "SpecSuite gets you a working, idiomatic first cut of a 3-tier app"; it is not a turnkey parity port.

## Pipeline actually executed

| Stage | Used? | Notes |
|---|---|---|
| SpecForge (`analyze`) | ✅ | Run 1 failed. Run 2 succeeded in 359 s and produced `spec/` |
| DBForge | ❌ not needed | The legacy app is EF6 **code-first** (schema and seed live in C#), so there is no DDL or stored-procedure estate to convert; SpecForge captured the models |
| Tinker | ❌ not used | Interactive, browser/GitHub-login driven, so it can't run unattended overnight. Not required for SpecSmith |
| SpecSmith V5 | ✅ | Attempt 5 completed (exit 0) and produced `modernized/` |

### Timeline (from `evidence/specsuite-logs/job.log`, UTC)

| # | Stage | Start | Duration | Exit | Outcome / cause |
|---|---|---|---|---|---|
| F1 | SpecForge | 04:22 | 835 s | 1 | Analysed vendored MVC5 `Scripts/` JS, hit AOAI 429s, then crashed: prototype-key TypeError (`module-generator.ts:257`) |
| F2 | SpecForge | 04:54 | 359 s | 0 | With `legacy/.specforgeignore` and `--concurrency 4`. 56,558-line spec.yaml, 14 diagrams, knowledge graph, parity tests |
| S1 | SpecSmith | 05:00 | 1072 s | 1 | `spawn ps ENOENT`: the image has no `procps` |
| S1r | SpecSmith resume | 05:35 | 4 s | 1 | Resume after a controller fault is refused |
| S2 | SpecSmith (plan v2) | 05:43 | 873 s | 1 | 14 rejected implementation plans ("unit.flows contains empty, duplicate or unknown identities"), then ENOENT `v5-proposal.json` |
| S3 | SpecSmith (plan v1) | 06:09 | 13,463 s | 130 (stopped) | Accepted Home, Health, DbContext and seed. Then stalled: the owner put console verification `.csproj`s inside the web folder → "No unambiguous runtime entry". Snapshot tagged `specsmith-attempt3-partial` |
| S3r | resume + verification profile | 09:55 | 2,611 s | 1 (stopped) | Still stalled: seeding check had "native-test-command-missing" (console verifier ≠ native test) |
| S4 | fresh + generation guidance | 10:39 | 652 s | 1 | Engine fault: "A source execution stop reason cannot grant a passing check" (guidance rules without a mechanical `check`) |
| **S5** | **fresh + guidance with checks** | **10:58** | **34,357 s (9.5 h)** | **0** | Delivered a clean checkpoint, status `working-unverified` |

## SpecForge output quality

- `spec/spec.yaml`: 3.8 MB and 56,558 lines, covering modules, functions, models, routes and flows.
- `spec/diagrams/`: architecture, ER, route map, flows and sequence diagrams (Mermaid).
- `spec/knowledge-graph.html`; parity test scaffolds in `spec/parity-tests/`.
- Gap analysis: **71 gaps, fidelity 28%** (`spec/gap-analysis.yaml`).
- Weakness: conventional MVC routes were extracted as `GET /`, `POST /` and so on, rather than `/Catalog/Details/{id}`. The Web API route template `api/{controller}/{id}` *was* captured (spec.yaml line 1189), but SpecSmith did not use it.

## Behaviour probe: legacy vs modernized

`tests/behavior-probe.ps1` runs the same HTTP cases against both apps. 17 of the 23 legacy cases are comparable on the modern app; the rest are legacy-only (IIS/LocalDB-specific).

| Case | Legacy | Modern | Why modern differs |
|---|---|---|---|
| home: list shows seeded items | ✅ | ❌ | Seed data invented ("Blue Mug"/"Contoso", 2 items) instead of the legacy CSV catalog (".NET Bot Black Hoodie" and others, 5 brands), although spec.yaml contains the legacy seed |
| paging | ✅ | ✅ | |
| details/1 shows item 1 @ 19.50 | ✅ | ❌ | Same invented-seed cause (renders "Blue Mug" @ 12.50) |
| details unknown → 404 | ✅ | ✅ | |
| details no id → 400 | ✅ | ✅ | |
| picture `/items/1/pic` → PNG | ✅ | ✅ | |
| `GET /api/brands` | ✅ | ❌ 404 | Implemented at **`/webapi/brands`** (returns JSON 200) |
| `GET /api/brands/2` | ✅ | ❌ 404 | Implemented at `/webapi/brands/2` |
| `/api/brands/999` → 404 | ✅ | ✅ | (passes trivially) |
| `DELETE /api/brands/2` | ✅ | ❌ 404 | Implemented at `/webapi/brands/{id}` |
| brand 2 still exists after DELETE | ✅ | ❌ | Route prefix |
| `/api` unrouted (404) in legacy | ✅ | ❌ 200 | SpecSmith *wired up* the legacy dead "Hello World" controller that legacy never routed |
| `GET /api/files` export | ✅ | ❌ 404 | Implemented at `/webapi/files` (returns an octet-stream brand payload) |
| create form with brand/type lists | ✅ | ✅ | |
| create invalid → re-show form | ✅ | ✅ | |
| create valid → redirect | ✅ | ❌ 200 | Probe posts brand 5, which doesn't exist in the invented 2-brand seed, so validation rejects it |
| created item visible | ✅ | ❌ | Follows from above |

**Modern: 7/17.** Most failures come from two root causes: **invented seed data** and **the `/webapi` route prefix**. Neither is a crash or a missing feature. Each would be a 1-line or 1-file fix, but that fix was deliberately *not* applied by hand.

## Code quality notes (modernized/)

Good:
- One solution (`eShopModernized.sln`), `src/` + `tests/` layout, .NET 8, nullable enabled. Builds with **0 warnings**.
- Clean layering: Controllers → `ICatalogService`/`CatalogService` → EF Core `CatalogContext` (SQLite), with models and a view model. Built-in DI replaces Autofac.
- Preserves legacy concepts: `CatalogItemIdGenerator` (HiLo-like ID allocation), picture controller with named route, a brand export endpoint that writes a `BinaryWriter` payload, and a `/health` endpoint.
- 11 xUnit integration tests using `WebApplicationFactory` cover the CRUD flow, pictures and the API.

Weak:
- Views are bare HTML (no `_Layout`, Bootstrap or CSS): functional but not demo-pretty.
- Invented seed data; route prefix drift (`/webapi`); exposes the dead legacy `/api` controller.
- Adds a `RouteDebugController` (`/__debug/*`) that should not ship.
- Ports the legacy `BinaryObjectSerializer` using `BinaryFormatter`, with `SYSLIB0011` suppressed. This is an insecure, obsolete API, though currently unused by the files endpoint; it should be removed.
- SpecSmith's own closeout claims all 15 requirement groups as `partial`, with none independently certified.

## Operator inputs supplied (no code edits)

| Input | Why |
|---|---|
| `legacy/.specforgeignore` (exclude `Scripts/`, `Content/`, `bin/`, `obj/`, `packages/`) | SpecForge's default ignore misses MVC5 vendored JS |
| SpecForge `--concurrency 4` | Avoid AOAI 429 storms |
| `ps` shim in `scripts/specsuite-run.sh` | Image lacks `procps`; SpecSmith spawns `ps` |
| `PLAN_VERSION=1` | Plan v2 validation loop is unrecoverable |
| Operator `verificationProfile` (HTTP runtime = `src/eShopModernized/eShopModernized.csproj`, ready `/health`) | Owner-created extra projects made the runtime entry ambiguous |
| `scripts/specsmith-guidance.json` (one .sln, xUnit tests in `tests/`, `/health`, all with mechanical file checks) | Stop the owner creating console verifiers; give it a native test command |

## SpecSuite bugs and feedback found

**SpecForge**
1. Default ignore set misses ASP.NET MVC5 `Scripts/` (vendored jQuery/Bootstrap/Modernizr are analysed as app code).
2. Crash: prototype-key TypeError in `module-generator.ts:257` (an identifier such as `constructor`/`__proto__` is used as an object key).
3. Conventional MVC route extraction is weak (`GET /` instead of `/Catalog/Details/{id}`).

**SpecSmith V5**
1. Image is missing `ps` (procps) → `spawn ps ENOENT` crash.
2. Resume is impossible after a controller fault.
3. Plan v2: "unit.flows contains empty, duplicate or unknown identities" repeats 14 times without naming the offending identity, then ENOENT on `v5-proposal.json` (`pipeline.ts:1702`).
4. The owner places auxiliary console `.csproj` files inside the web project folder, so SpecSmith's own runtime discovery then says "No unambiguous runtime entry" and stalls for hours.
5. Console verifier programs aren't accepted as native test commands ("native-test-command-missing"), causing a stall with no recovery path.
6. Generation guidance: a `required` rule without a mechanical `check` crashes the engine (`generation-profile.ts:299` sets `unavailableReason:'prerequisite'` on a check that `state-schema.ts:196-199` forbids from passing).
7. **Fidelity:** invents seed data although the spec carries the legacy seed; ignores the captured `api/{controller}/{id}` template and uses `/webapi`; routes a controller the legacy app never routed.
8. **Speed:** about 60 owner turns in 9.5 h for a ~30-file app.
9. Delivery package embeds the container's NuGet HTTP cache (`runtime-home/.../http-cache/...$ps:_api.nuget.org...`). Those paths contain `:`, and other package paths exceed MAX_PATH, so **the `specsuite-run` branch cannot be checked out on Windows**. Main excludes the cache and flattens the rest.

## Reproduce

- Legacy: `.github/workflows/legacy.yml` (windows-latest), or locally `scripts/run-legacy.ps1`.
- Modern: `.github/workflows/modern.yml`, or locally `pwsh scripts/run-modern.ps1 -Root modernized -Evidence out -Port 5099`, then browse `http://localhost:5099/`.
- SpecSuite run: `scripts/specsuite-run.sh` as the ACA job container command (env `STAGES`, `PLAN_VERSION=1`, `RUNTIME_ENTRY`, `GUIDANCE=1`).

## Evidence index

- `evidence/legacy/`: legacy build/run/probe (23/23).
- `evidence/modern/`: modern build/test/run/probe summaries. `*.local.json` are from my laptop; `ci/` is from GitHub Actions run 41239949155 (ubuntu, .NET 8), whose result is identical: build 0/0, tests 11/11, probe 7/17.
- `evidence/specsuite-logs/`: job timeline, SpecForge and SpecSmith logs, configs used.
- `evidence/specsmith-v5/`: SpecSmith state (plan, closeout, obligations, metrics).
- `evidence/specsmith-delivery/`: SpecSmith delivery receipts and verification records (`.trx`, build and runtime results), flattened from the delivery package to stay under Windows MAX_PATH.
- Git tag `specsmith-attempt3-partial`: earlier partial attempt, kept for comparison.

