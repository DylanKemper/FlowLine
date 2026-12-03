# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

FlowLine is a calculator for the Minecraft **Create** mod: it converts between a machine's RPM and its item throughput (items/sec). It's a standalone **Blazor WebAssembly** app (.NET 10) with no backend. Everything runs in the browser and it's hosted as static files on GitHub Pages at https://dylankemper.github.io/FlowLine/.

The project is mid-migration from an older Windows Forms app (`C:\Users\kempe\OneDrive\Documents\Coding\Create Mod Logic`, .NET Framework 4.8). Code is being ported across by hand, following the design document and step-by-step guide at https://claude.ai/artifact/9GLS587NnNUDgE7jWFco2j (Parts E–I are still to do). As of this writing, the Core and test projects are empty and Web is the Blazor template.

## Commands

Run from the repo root.

```bash
dotnet build
dotnet test
dotnet test --filter "FullyQualifiedName~CrushingWheelTests"        # one test class
dotnet test --filter "Name=RpmRoundTrip_FindsSmallestRpmThatReachesThroughput"   # one test method
dotnet watch --project src/FlowLine.Web       # dev server with hot reload, http://localhost:5116
dotnet format                                 # apply .editorconfig rules
dotnet format --verify-no-changes             # check only
dotnet publish src/FlowLine.Web -c Release -o out   # static site lands in out/wwwroot
```

## Build configuration

- `Directory.Build.props` sets `TargetFramework` (net10.0), `Nullable`, `ImplicitUsings` and `TreatWarningsAsErrors` for every project. Don't re-add these in individual `.csproj` files. Any compiler warning fails the build, locally and in CI.
- `global.json` pins the SDK to the 10.0 band (`rollForward: latestFeature`).
- `.editorconfig` is Microsoft's .NET template with one change: `insert_final_newline = true`.
- Tests use MSTest 4: use `Assert.ThrowsExactly<T>`, since `Assert.ThrowsException` no longer exists. `FlowLine.Web.Tests` uses bUnit 2 (`BunitContext`, `Render<T>`).

## Architecture

Solution `FlowLine.slnx`:

- `src/FlowLine.Core`: all calculation logic (machines, root solving, recipe data). It must stay free of browser and Blazor dependencies (no `IJSRuntime`, `NavigationManager` and so on), so it can be tested without a browser. MathNet.Numerics provides Brent's method.
- `src/FlowLine.Web`: Blazor WASM UI with the PWA option (service worker plus manifest). It references Core.
- `tests/FlowLine.Core.Tests` and `tests/FlowLine.Web.Tests`, one for each project.

Planned design (see the design document for details):

- Each machine derives from `MachineBase : IMachine` and describes its inputs as `MachineVariable` records (key, label, unit, min/max/step, default, solvable). The UI generates its inputs from this metadata, so adding a machine should only touch Core: the class, registration in `MachineCatalog`, and tests.
- `MachineBase.Solve` validates inputs once for all machines and throws for inputs that are unknown, missing or out of range. Problems with valid inputs, such as a throughput target above what 256 RPM can reach, are returned as a `SolveResult` warning, not thrown.
- Machines call `RootSolver`, never MathNet directly, so the solving method can be changed in one place.
- `recipe_durations.json` is an **embedded resource** in Core, loaded by `RecipeCatalog` with System.Text.Json source generation (not Newtonsoft, which breaks under trimming).
- The calculator's state is kept in the URL query string (shareable links) and in localStorage (last setup). There's no server-side storage.

## Deployment (GitHub Pages)

`.github/workflows/deploy.yml` runs `dotnet test` and `dotnet publish` on every PR and every push to `main`; only pushes to `main` deploy. Behaviour specific to GitHub Pages:

- The site is served from `/FlowLine/`, not `/`. CI rewrites `<base href="/" />` in `index.html` using the repo name, so keep that tag exactly as it is.
- In Razor, write links **without a leading slash** (`href="machine/..."`). Links resolve against `<base href>`, and a leading slash breaks them on Pages.
- CI copies `index.html` to `404.html` so direct links to routes work, and adds `.nojekyll` so `_framework/` is served.
- Known issue: editing `index.html` after publish invalidates its hash in the service worker's asset manifest, which can break offline install (integrity errors) even though the site works online. This is to be fixed in Part H.

## Porting from the old repo

Known bugs in the old code to fix when porting each file:

- `MechanicalPress.MinimumItemsPerSec = 1 / 12` is integer division, so it equals 0. It should be `1.0 / 12`.
- The Crushing Wheel's forward formula doesn't use `Math.Floor`, but the inverse does. Merge them into one shared function. Whether `Floor` matches the game is still undecided, and the existing test values assume no `Floor`.
- Brent's method throws when the target is unreachable (no sign change in [0, 256]). Check the bracket first.
- Remove the Windows-only `using System.Drawing.Drawing2D`. Replace the custom `Clamp` with `Math.Clamp`, and `Math.Log(x, 2)` with `Math.Log2`.

## Git workflow

- Work on a branch (`feature/…`, `chore/…`) and merge through a PR to `main`. The `build` check must pass.
- **Never add Claude attribution.** Don't add `Co-Authored-By: Claude …` trailers to commits, or "Generated with Claude Code" lines to PR descriptions. The owner doesn't want Claude listed as a contributor.
