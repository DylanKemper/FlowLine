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

- `src/FlowLine.Core`: all calculation logic (machines, the RPM search, recipe data). It must stay free of browser and Blazor dependencies (no `IJSRuntime`, `NavigationManager` and so on), so it can be tested without a browser. The MathNet.Numerics package reference is left over from scaffolding and is to be removed (decision D1).
- `src/FlowLine.Web`: Blazor WASM UI with the PWA option (service worker plus manifest). It references Core.
- `tests/FlowLine.Core.Tests` and `tests/FlowLine.Web.Tests`, one for each project.

### Confirmed decisions

These were decided on 2026-12-04 and are recorded in full in the "Project decisions" section of the design document. Where older parts of that document (notably Part E's code) disagree, these decisions win.

- **Target game version:** the latest stable Create, currently **6.0.10 for Minecraft 1.21.1 (NeoForge)**. Formulas and test values are pinned to it. Base Create recipes only; add-on mods and user-defined recipes are future work.
- **D1, solving:** the answer is the lowest **whole** RPM (0–256) whose tick-accurate output meets the target, found by searching every value. No root finder, no MathNet. Calculate on demand (257 evaluations take microseconds); don't add precomputed tables or caches unless profiling shows a need.
- **D2, precision:** `double` with one shared tolerance constant (1e-9) in Core. RPM is an integer; rates are displayed to 2 decimal places. Never compare display-rounded values.
- **D3, rounding:** round up so every machine keeps up with what feeds it. Round down only when the next machine can't go faster (at 256 RPM, or its speed fixed by the user). Overridable per stage.
- **D4, UI default:** no settings. Show the actual achieved rate, each stage's busy %, and the limiting stage; overrides go in an Advanced panel.
- **D5, recipes:** machines return **operations per second**. Recipes list inputs (item, count) and outputs (item, count, chance) and turn operations into item rates. Chance outputs use the expected value.
- **D6, chains:** plan backwards from a target first ("I want 2 gravel/s"); forwards from a supply later.
- **D7:** each chain stage has its own RPM, and results report how many speed controllers are needed.
- **D8:** when 256 RPM isn't enough, chains work out the number of parallel machines; the single-machine calculator warns with an "or use N machines" hint.
- **D9, data:** recipes are hand-maintained JSON embedded in Core, with a `createVersion` field. The mod's own files are never parsed or copied.
- **D10, milestones:** (1) single-machine calculator with recipes, (2) production chains, (3) extras: forward planning from a supply, shared-shaft mode, worst-case chances, theoretical RPM.

### Scope

- **Milestone 1 machines:** Mechanical Press, Crushing Wheels, Millstone, Mechanical Mixer, Mechanical Saw, and Encased Fan processing (washing, smelting, smoking, haunting).
- **Formulas** come from the Create wiki and from reading Create 6.0.10's source; the owner confirms two or three values per machine by timing them in the game. Don't copy Create code or data files.
- **Stress (SU):** every result shows the stress the setup needs, from milestone 1.
- **Transport limits** (belts first, then chutes, funnels, Mechanical Arms) count as chain bottlenecks in milestone 2.
- **Units:** items/s as the standard, with a remembered per minute / per hour switch.
- **No Minecraft or Create textures** without permission. Use text names and FlowLine's own simple icons, kept swappable. See "Game sprites and licensing" below before adding any.
- **Phones are first-class:** every screen, chains included, needs a designed phone-width layout.
- **Share links:** single-machine setups in the URL as they are; chain links compressed.

### Planned structure

- Each machine derives from `MachineBase : IMachine` and describes its inputs as `MachineVariable` records (key, label, unit, min/max/step, default, solvable). The UI generates its inputs from this metadata, so adding a machine should only touch Core: the class, registration in `MachineCatalog`, and tests.
- `MachineBase.Solve` validates inputs once for all machines and throws for inputs that are unknown, missing or out of range. Problems with valid inputs, such as a target above what 256 RPM can reach, are returned as a `SolveResult` warning, not thrown.
- Machines call `RootSolver` (the whole-number search) rather than searching themselves, so the method lives in one place.
- Recipe data is an **embedded resource** in Core, loaded by `RecipeCatalog` with System.Text.Json source generation (not Newtonsoft, which breaks under trimming).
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
- The old code's Brent's-method solving (MathNet) is not ported. It's replaced by the whole-number search (D1).
- Remove the Windows-only `using System.Drawing.Drawing2D`. Replace the custom `Clamp` with `Math.Clamp`, and `Math.Log(x, 2)` with `Math.Log2`.

## Game sprites and licensing

Create's code is MIT, but everything under its `src/main/resources/assets/` (textures, item sprites) is All Rights Reserved ([Create's LICENSE.md](https://github.com/Creators-of-Create/Create/blob/mc1.21.1/dev/LICENSE.md)). Mojang's [usage guidelines](https://www.minecraft.net/en-us/usage-guidelines) prohibit redistributing raw game textures.

- **Get the Create team's permission before deploying any game sprites.** Until then, ship text names and FlowLine's own icons.
- Sprites live in a dedicated assets folder under a **separate licence**, and both `LICENSE` and `README.md` must say so. FlowLine's MIT licence covers its own code only.
- Before launch with sprites:
  - Show the disclaimer "NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT."
  - Credit the owners in a footer or About section: vanilla sprites to Mojang Studios, Create sprites to The Creators of Create.
  - Never make "Minecraft" the first or dominant word in the site's name or logo.
  - Keep the site fully free: no ads, paywalls, paid tiers or donations.
  - Render icons only inside the UI. Never offer sprite downloads, zips or sprite sheets.

## Git workflow

- Work on a branch (`feature/…`, `chore/…`) and merge through a PR to `main`. The `build` check must pass.
- **Never add Claude attribution.** Don't add `Co-Authored-By: Claude …` trailers to commits, or "Generated with Claude Code" lines to PR descriptions. The owner doesn't want Claude listed as a contributor.
