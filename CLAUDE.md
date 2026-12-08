# CLAUDE.md - nina-sky-flat-calculator

NINA plugin "Sky Flat Planner": an ordered filter table and one sequencer instruction, **Multi-Filter Sky Flats**, that takes flats for several filters in table order, retrying each until it has its flats or the sky has passed it. Overview and install: [README.md](README.md). Reference: [docs/research.md](docs/research.md), [docs/validation.md](docs/validation.md). Release notes: [CHANGELOG.md](CHANGELOG.md).

## Layout
- Upstream: https://github.com/jewzaam/nina-sky-flat-calculator (Apache-2.0, chosen by the owner). Work goes through the fork `thelenorith/nina-sky-flat-calculator` and PRs.
- `src/SkyFlat.Core` (net8.0): `FlatSeek` only: the dawn/dusk direction logic (readiness frame, "not yet" vs "passed", histogram band classification, table order, new-filter detection). No NINA dependency, unit tested.
- `src/SkyFlat.Plugin` (net8.0-windows, NINA.Plugin 3.2.0.9001): `MultiFilterSkyFlats` (the instruction; one readiness frame per attempt, then NINA's own `SkyFlat` with the table row's settings; all awaits take NINA's token so a container's Sun altitude condition can interrupt it), `FlatTableViewModel` + `FlatRow` (the table, reconciled with the NINA profile's filter list by `FlatSeek.Reconcile`: add new names with defaults, remove rows whose name is gone, no rename detection, an empty list changes nothing, the current-filter row is never removed; one settings file per NINA profile, `%LOCALAPPDATA%\NINA\SkyFlatPlanner\settings-<profile id>.json`; older files' other fields are ignored), the dockable panel (`DockableTemplates.xaml`), `FilterChoice` (tick-boxes), `SkyFlatPlugin` (manifest and the static bridge to the view model).
- Release machinery (see README "Releasing"): `scripts/ship-list.ps1` is the one list of shipped files (`SkyFlat.Plugin.dll`, `SkyFlat.Core.dll`, `LICENSE`; NINA already ships everything else) used by `install.ps1` (`make install`, NINA must be closed) and `build-package.ps1`; `build-manifest.ps1` writes `manifest.json` from `AssemblyInfo.cs` + the zip checksum; `version-check.ps1`; `publish-manifest.ps1` (local, your `gh` auth); `manifest.schema.json` is vendored from isbeorn/nina.plugin.manifests (commit ebad38e) for `make test-manifest`. `.github/workflows/release.yml` tags and publishes on merge to main when the version is new.
- `sequences/` and `scripts/new-*.ps1`: sample sequences and their generators (the filter-table nesting; a plugin-free morning data-collection sequence). NINA's UIA tree is shallow: drive the UI by screen coordinates and read `%LOCALAPPDATA%\NINA\Logs`.
- Tests: `dotnet test tests/SkyFlat.Core.Tests` (net10.0). Gate: `make check`.
- The earlier sky model, run planner, test mode and `PlannedSkyFlats` instruction were removed before the first release; they are in git at the tag `archive/sky-model`.

## Verified in NINA 3.2.0.9001
UI: panel table (rows from the profile, Up/Down, defaults), the instruction in the Advanced Sequencer, its mini view, tick-boxes applied from a loaded sequence. NINA's Sun altitude loop condition was shown to interrupt a running instruction (a wait inside a guarded set was cancelled at the threshold; checked every 5 s, source `LoopForAltitudeBase`). NOT run against a camera or sky (no hardware): the readiness frame, the NINA Sky Flat child, the pass-by logic, and the interrupt of this instruction.

Real morning data (2026-12-08, C9E f/10, ASI2600MM) informed the design: a failed NINA Sky Flat search costs about 20 frames (about 3.8 min at 10 s), which is why the readiness frame exists; see [docs/validation.md](docs/validation.md).

## Deviations from the standards (deliberate)
- Plugin project has `Nullable` disabled (WPF/MEF/Newtonsoft code); Core and tests have it enabled.
- Tests target net10.0, not net8.0: this machine only has the .NET 10 runtime. Core stays net8.0.
- Settings are per-profile JSON files, not `PluginOptionsAccessor`; there is no Options page.
- The view model is a static bridge (`SkyFlatPlugin.GetModel`) because the manifest, dockable and sequence item live in separate MEF containers.
- No Moq/FluentAssertions; plugin-side code (Clone, Execute, view model) has no unit tests because it needs NINA assemblies, so the coverage gate (90% lines) covers `SkyFlat.Core` only.
- Not adopted from the standards: CommunityToolkit.Mvvm view models, `Initialize()`-time model creation (the dockable and the instruction need the model before it).
- `make check` works on this host (GNU Make 4.4.1, winget `ezwinports.make`, per-user, installer hash verified by winget, unsigned, Defender scan clean; open a new shell for PATH). It runs `dotnet format --verify-no-changes`, the document reachability check, the version check, then `scripts/check.ps1` (build + tests with a 90% Core line-coverage gate). `make help` needs grep/sed from Git for Windows on PATH.

## Compatibility surfaces
Changing these breaks users: the settings file schema and location, the `MultiFilterSkyFlats` class name and its serialized properties (saved sequences), the plugin GUID. Treat changes as breaking (minor bump while 0.x) and note them in the changelog.

## Limits
One camera setting set per filter (no per-attempt changes), no OSC/Bayer awareness, the readiness frame assumes the camera's histogram mean is meaningful (no star-field or cloud check), and a filter that never becomes ready holds up the filters behind it until the surrounding Sun altitude condition ends the loop.