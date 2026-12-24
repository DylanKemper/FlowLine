# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

FlowLine is a calculator for the Minecraft **Create** mod: it converts between a machine's RPM and its item throughput (items/sec). It's a standalone **Blazor WebAssembly** app (.NET 10) with no backend. Everything runs in the browser and it's hosted as static files on GitHub Pages at https://dylankemper.github.io/FlowLine/.

The project is mid-migration from an older Windows Forms app (`C:\Users\kempe\OneDrive\Documents\Coding\Create Mod Logic`, .NET Framework 4.8). Code is being ported across by hand, following the design document at https://claude.ai/artifact/9GLS587NnNUDgE7jWFco2j, whose section 12 has the full 12-step plan for milestone 1.

### Current progress

Last updated 2026-12-24. Update this section in the PR that finishes a step.

- **Done, steps 1–5:** Core cleanup, items and recipes, the recipe import tool, the machine contract and one-stage `Planner`, and the Mechanical Press. `recipes.json` has the 8 base pressing recipes.
- **In progress, step 6 (calculator page), split into three PRs:**
  - **6a** (`feature/calculator-state`): `CalculatorState`, `AddFlowLine()` and a rough unstyled page at `/`. Merged (PR 18).
  - **6b:** the real components and styling, following the mockup at https://claude.ai/artifact/Nvt8F2DEPyuZj5zEwrotp1. Split into three PRs:
    - **Inputs and units** (`feature/calculator-inputs`): `NumberField`, `UnitSwitch` and `UnitPreference`. Merged (PR 20).
    - **Panels** (`feature/calculator-panels`): `RecipePicker`, `MachinePanel`, `WarningPanel`, `ResultPanel`, and `ItemIcons` for item names, initials and colours. Merged (PR 21).
    - **Look** (`feature/calculator-look`): page layout, header, footer, `MachineList`, `MachineArt`, all styling in `wwwroot/css/app.css`, and JetBrains Mono, self-hosted in `wwwroot/fonts`.
  - **6c:** phone layout and accessibility, checked in the browser.
- **Still to do:** 7 Crushing Wheels; 8 Millstone, Mixer and Saw; 9 Encased Fan; 10 share links and remembered setup; 11 polish (manifest, icons, loading screen; offline install already works); 12 launch.

## How the owner likes to work

- **Tests first.** For each step, write the tests (with stubs so they compile) and show that they fail. Then give the owner the code in chat to type in themselves, unless they ask you to implement it. Check that the code passes before handing it over, and leave the stubs in place.
- **Check their version** when they say it's done: run every test and `dotnet format --verify-no-changes`, and explain anything that's wrong so they can fix it.
- **Explain new code file by file:** what it does, why, and how it connects to the rest of the app.
- **Keep PRs small.** Split a big step into parts that can each be reviewed alone.
- **Recommend one option** with the reasons when there's a choice to make.
- **Commit and push only when asked.** The owner opens and merges the PRs.
- **Ask before downloading anything.**
- **Start a new chat for each step or PR.** Keep "Current progress" above up to date so the next chat can pick up from it.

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

# Regenerate recipes.json from an extracted Create source download (release tag mc1.21.1-6.0.10)
dotnet run --project tools/FlowLine.RecipeImport -- <create-folder> --create-version 6.0.10
```

## Build configuration

- `Directory.Build.props` sets `TargetFramework` (net10.0), `Nullable`, `ImplicitUsings` and `TreatWarningsAsErrors` for every project. Don't re-add these in individual `.csproj` files. Any compiler warning fails the build, locally and in CI.
- `global.json` pins the SDK to the 10.0 band (`rollForward: latestFeature`).
- `.editorconfig` is Microsoft's .NET template with one change: `insert_final_newline = true`.
- Tests use MSTest 4: use `Assert.ThrowsExactly<T>`, since `Assert.ThrowsException` no longer exists. `FlowLine.Web.Tests` uses bUnit 2 (`BunitContext`, `Render<T>`).

## Architecture

Solution `FlowLine.slnx`:

- `src/FlowLine.Core`: all calculation logic (machines, the RPM search, recipe data). It must stay free of browser and Blazor dependencies (no `IJSRuntime`, `NavigationManager` and so on), so it can be tested without a browser.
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
- **D8** (revised 2026-12-22): when 256 RPM isn't enough, chains work out the number of parallel machines. The single-machine calculator has a machine-count stepper (default 1, sent to the planner as the stage's `FixedCount`), and its "needs more machines" warning has a one-tap button ("Use 2 presses") that sets the count to the suggested number. The calculator has no automatic count; automatic sizing is for chains. Splitting items between parallel machines (belts, funnels) is part of milestone 2's transport limits; until then the calculator assumes each machine is fed enough.
- **D9, data** (revised 2026-12-16): recipes are JSON embedded in Core, with a `createVersion` field. `recipes.json` is generated by a **development-time import tool** that reads Create's recipe files from a pinned release tag (`mc1.21.1-6.0.10`), keeps base Create recipes only, and converts them to FlowLine's format. Item names and the item chosen for each ingredient tag (such as `c:ingots/iron` → `minecraft:iron_ingot`) are hand-written lists, because names live in Create's All Rights Reserved language files. The app never fetches anything from GitHub at runtime.
- **D10, milestones:** (1) single-machine calculator with recipes, (2) production chains, (3) extras: forward planning from a supply, shared-shaft mode, worst-case chances, theoretical RPM.

### Architecture decisions

Decided on 2026-12-16. The design document's Core and Web sections describe them in full.

- **A1, one engine:** the single-machine calculator is a chain with one stage. The same planner handles rounding (D3), stress, parallel machines (D8) and share links for both; the calculator's "+" button adds a stage.
- **A2, formulas in code:** each machine is a small C# class with its formula. Recipes are data (JSON, D9). Don't move formulas into JSON.
- **A3, settings as metadata:** machines declare their extra settings (number ranges or lists of choices, such as stack size or fan processing type) as metadata, and the UI builds the controls from it. Adding a machine still only touches Core.
- **A4, fixed-rate machines:** a machine says whether RPM affects its speed. The Encased Fan's processing speed doesn't depend on RPM (it only needs to be turning), but several fans process items at the same time, so for the fan the lever is the **number of fans**, not RPM. The planner and UI handle both kinds.
- **A5, item IDs:** namespaced strings such as `minecraft:cobblestone` and `create:crushed_raw_iron`. They key recipes, share links and the icon lookup.
- **A6, share-link versions:** every share link carries a format version (`v=1`), so old links keep working after changes.
- **Defaults:**
  - Core works only in items per second; per minute and per hour are display-only in Web.
  - State is a plain `CalculatorState` service with a change event; no state library.
  - English only, numbers always use "." (fits `InvariantGlobalization`).
  - Icons come from one swappable service keyed by item ID, falling back to FlowLine's own icon or the item's initials.
  - Values measured in the game go into `[DataRow]` tests, each noting the Create version.

### Scope

- **Milestone 1 machines:** Mechanical Press, Crushing Wheels, Millstone, Mechanical Mixer, Mechanical Saw, and Encased Fan processing (washing, smelting, smoking, haunting). The fan's processing speed doesn't depend on RPM; more fans process more items at once (A4).
- **Formulas** come from the Create wiki and from reading Create 6.0.10's source; the owner confirms two or three values per machine by timing them in the game. Don't copy Create's code. Recipe data enters only through the import tool (D9).
- **Stress (SU):** every result shows the stress the setup needs, from milestone 1.
- **Transport limits** (belts first, then chutes, funnels, Mechanical Arms) count as chain bottlenecks in milestone 2.
- **Units:** items/s as the standard, with a remembered per minute / per hour switch.
- **No Minecraft or Create textures** without permission. Use text names and FlowLine's own simple icons, kept swappable. See "Game sprites and licensing" below before adding any.
- **Phones are first-class:** every screen, chains included, needs a designed phone-width layout.
- **Share links:** single-machine setups in the URL as they are; chain links compressed.

### Design direction

Chosen on 2026-12-22 for the calculator page. The mockup linked under "Current progress" shows it.

- **Look:** close to vanilla Minecraft menus and Create's Ponder screen: dark, simple panels, bevelled stone-style buttons, inset inventory slots for items, and brass as the one accent colour. Kirk McDonald's Factorio calculator is the reference for dark, simple text.
- **Original CSS only.** Never copy game textures or Mojang's font.
- **Font:** JetBrains Mono (SIL OFL), self-hosted so the app works offline, and listed in `THIRD-PARTY-NOTICES.md`. A pixel font was tried and rejected as hard to read.
- **Accessibility:** touch targets of at least 44 px, text contrast of at least 4.5:1, a real label on every input, visible keyboard focus, clear messages for invalid input, and no looping animation when the device asks for reduced motion.
- **Chains (milestone 2):** structured like Satisfactory Tools' planner, but with much less on screen, because the owner found that one overwhelming.
- Use the frontend-design skill for UI work, if it's available.

### Planned structure

Core namespaces: `Items`, `Recipes`, `Machines`, `Planning`, `Sharing`. The design document has the full type sketches.

- **Machines only go forwards.** `IMachine.OperationsPerSecond(rpm, recipe, settings)` gives one machine's rate. Machines never solve for RPM themselves; the inverse always comes from `RpmSearch` (D1), so the two directions can't disagree. Each machine also declares `SpeedEffect` (scales with RPM, or fixed rate: A4), its minimum RPM, its stress impact (SU per RPM) and its `MachineSetting` metadata (A3).
- **Recipes turn operations into items** (D5): inputs and outputs per operation, outputs with a chance, using the expected value. `recipes.json` is an **embedded resource** in Core with a `createVersion` field, loaded by `RecipeCatalog` with System.Text.Json source generation (not Newtonsoft, which breaks under trimming). Don't edit `recipes.json` by hand: change the import tool or its hand-written lists (`tools/FlowLine.RecipeImport`), rerun it, and review the diff.
- **`Planner` is the one engine** (A1). It takes a `Chain` of stages (machine, recipe, settings, optional fixed RPM or machine count) and a target, and returns a `Plan`: each stage's RPM, machine count, busy %, stress and warnings, plus the actual output, total stress, speed controller count and limiting stage. The single-machine calculator is a one-stage chain.
- **Errors:** settings that are unknown, missing or out of range throw (the UI prevents them). Valid requests that can't be met, such as a target above what 256 RPM gives, come back as warnings in the `Plan`, never as exceptions.
- **`ShareCodec`** (Core, so it's testable) turns a chain into a versioned query string (A6) and back.
- **Web** holds the state (`CalculatorState`), URL sync, localStorage, the unit preference and the icon service. The calculator's state lives in the URL query string (share links) and in localStorage (last setup). There's no server-side storage.

## Deployment (GitHub Pages)

`.github/workflows/deploy.yml` runs `dotnet test` and `dotnet publish` on every PR and every push to `main`; only pushes to `main` deploy. Behaviour specific to GitHub Pages:

- The site is served from `/FlowLine/`, not `/`. CI rewrites `<base href="/" />` in `index.html` using the repo name, so keep that tag exactly as it is.
- In Razor, write links **without a leading slash** (`href="machine/..."`). Links resolve against `<base href>`, and a leading slash breaks them on Pages.
- CI copies `index.html` to `404.html` so direct links to routes work, and adds `.nojekyll` so `_framework/` is served.
- CI rewrites the `<base href>` **before** `dotnet publish`. Publishing records a hash of every file for the service worker, so never change a published file that is listed in `service-worker-assets.js`: browsers would reject the offline install.
- The service worker only saves the file types listed in `service-worker.published.js`. Add any new type there, or it will be missing offline.

## Porting from the old repo

Known bugs in the old code to fix when porting each file:

- `MechanicalPress.MinimumItemsPerSec = 1 / 12` is integer division, so it equals 0. It should be `1.0 / 12`.
- The Crushing Wheel's forward formula doesn't use `Math.Floor`, but the inverse does. Merge them into one shared function. Whether `Floor` matches the game is still undecided, and the existing test values assume no `Floor`.
- The old code's Brent's-method solving (MathNet) is not ported. It's replaced by the whole-number search (D1).
- Remove the Windows-only `using System.Drawing.Drawing2D`. Replace the custom `Clamp` with `Math.Clamp`, and `Math.Log(x, 2)` with `Math.Log2`.

## Game sprites and licensing

Create's code and data files (including its recipe JSON) are MIT, but everything under its `src/main/resources/assets/` (textures, item sprites, language files with item names) is All Rights Reserved ([Create's LICENSE.md](https://github.com/Creators-of-Create/Create/blob/mc1.21.1/dev/LICENSE.md)). Mojang's [usage guidelines](https://www.minecraft.net/en-us/usage-guidelines) prohibit redistributing raw game textures.

- **Recipe data is MIT:** because `recipes.json` is derived from Create's recipe files, keep Create's copyright notice and MIT licence text in `THIRD-PARTY-NOTICES.md` and credit Create on the About page. Never copy anything from Create's `assets/` folder, including its language files.
- **Get the Create team's permission before deploying any game sprites.** Until then, ship text names and FlowLine's own icons.
- Sprites live in a dedicated assets folder under a **separate licence**, and both `LICENSE` and `README.md` must say so. FlowLine's PolyForm Noncommercial licence covers its own code only.
- Before launch with sprites:
  - Show the disclaimer "NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT."
  - Credit the owners in a footer or About section: vanilla sprites to Mojang Studios, Create sprites to The Creators of Create.
  - Never make "Minecraft" the first or dominant word in the site's name or logo.
  - Keep the site fully free: no ads, paywalls, paid tiers or donations.
  - Render icons only inside the UI. Never offer sprite downloads, zips or sprite sheets.

## Git workflow

- Work on a branch (`feature/…`, `chore/…`) and merge through a PR to `main`. The `build` check must pass.
- **Never add Claude attribution.** Don't add `Co-Authored-By: Claude …` trailers to commits, or "Generated with Claude Code" lines to PR descriptions. The owner doesn't want Claude listed as a contributor.
