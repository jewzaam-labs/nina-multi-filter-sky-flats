# CLAUDE.md - nina-multi-filter-sky-flats

<!-- Created-by: Claude Code -->

NINA plugin "Multi-Filter Sky Flats" (installs as `Multi-Filter Sky Flats`): one sequencer instruction, **Multi-Filter Sky Flats**, holding an ordered list of filters (each with its own exposure limits, binning, gain and offset) that takes flats for them in order, retrying each until it has its flats or the sky has passed it. Overview and install: [README.md](README.md). User docs: [docs/user-guide.md](docs/user-guide.md) (keep both in step with the instruction's behavior). The plugin's long description (what NINA shows) comes from [docs/description.md](docs/description.md): edit it, then run `make sync-description` to copy it into `AssemblyInfo.cs` (`make check` fails when they differ; the manifest limit is 10000 characters). Reference: [docs/research.md](docs/research.md), [docs/validation.md](docs/validation.md). Release notes: [CHANGELOG.md](CHANGELOG.md).

## Layout
- Upstream: https://github.com/jewzaam-labs/nina-multi-filter-sky-flats (Apache-2.0, chosen by the owner). Work goes through a fork and PRs.
- `src/NinaMultiFilterSkyFlats.Core` (net8.0): `FlatSeek` only: the dawn/dusk direction logic (readiness frame, "not yet" vs "passed", histogram band classification, rising or setting from two Sun altitudes). No NINA dependency, unit tested.
- `src/NinaMultiFilterSkyFlats` (net8.0-windows, NINA.Plugin 3.2.0.9001): `MultiFilterSkyFlats` (the instruction: the filter list, the list editor commands, one readiness frame per attempt, then NINA's own `SkyFlat` with the row's settings; all awaits take NINA's token so a container's Sun altitude condition can interrupt it), `FilterFlatRow` (one row, serialized in the sequence), the XAML template and its code-behind (`MultiFilterSkyFlatsTemplates`), `MultiFilterSkyFlatsPlugin` (manifest only). The plugin has no panel, no settings file and stores nothing in the NINA profile; a new row is pre-filled once from the profile filter's Flat Wizard settings (exposure limits, binning, gain, offset) and is independent afterwards.
- Release machinery (see README "Releasing"): `scripts/ship-list.ps1` is the one list of shipped files (`NinaMultiFilterSkyFlats.dll`, `NinaMultiFilterSkyFlats.Core.dll`, `LICENSE`; NINA already ships everything else) used by `install.ps1` (`make install`, NINA must be closed) and `build-package.ps1`; `build-manifest.ps1` writes `manifest.json` from `AssemblyInfo.cs` + the zip checksum; `version-check.ps1`; `publish-manifest.ps1` (local, uses the `gh` login); `manifest.schema.json` is vendored from isbeorn/nina.plugin.manifests (commit ebad38e) for `make test-manifest`. `.github/workflows/release.yml` tags and publishes on merge to main when the version is new.
- `scripts/plugin-info.ps1` holds the paths and the version lookup the build, package, install and release scripts share. NINA's UIA tree is shallow: drive the UI by screen coordinates and read `%LOCALAPPDATA%\NINA\Logs`.
- Tests: `dotnet test tests/NinaMultiFilterSkyFlats.Core.Tests` (net10.0). Gate: `make check`.
- The earlier sky model, run planner, test mode, `PlannedSkyFlats` instruction, filter panel and per-profile table were removed before the first release; they are in git at the tag `archive/sky-model` (the model) and in earlier commits of the PR (the table).

## Verified in NINA 3.2.0.9001
UI: the instruction's list (rows, Run switch, binning as 1x1, "(camera)" placeholders, Up/Down/Remove, Add filter from the profile with Flat Wizard pre-fill), its mini view, and a save of the sequence from NINA (rows serialized with their values and survive in the file).

Run, with NINA's Simulator Camera (Random mode, fixed mean) and the Manual Filter Wheel: a run with the mean at the target took the readiness frame (InRange), NINA's Sky Flat found an exposure and saved 15 of 15 FITS flats, and a row for a filter that is not in the wheel list was skipped with a warning while the others ran. A run where the Sun was setting and the mean was too bright stayed in the not-ready loop (a readiness frame every 10 s) until NINA's Sun altitude loop condition interrupted it, and the instruction ended with its summary. A container with the instruction and no iteration limit repeated the instruction over and over; "Loop for iterations" set to 1 stops that, so the sample sequence has both conditions.

Real sky (version 0.1.10.0, docs/validation.md sections 8 and 9): the Sun direction (setting and rising), the test frame and the wait for the window, NINA's Sky Flat search, real filter changes, and full sets for S, H, O (evening) and B, G, S (morning). L, R, O and H stopped after 2 of 15 flats in the morning, when NINA's Sky Flat predicted an exposure above the maximum at the window edge. NOT run on a real sky: the "passed" path and any version after 0.1.10.0 (the target-based hand-over, the far-end passed check, the status text and the start check changed since).
Real morning data (2026-12-08, C9E f/10, ASI2600MM) informed the design: a failed NINA Sky Flat search costs about 20 frames (about 3.8 min at 10 s), which is why the readiness frame exists; see [docs/validation.md](docs/validation.md).

## Deviations from the standards (deliberate)
- Plugin project has `Nullable` disabled (WPF/MEF/Newtonsoft code); Core and tests have it enabled.
- Tests target net10.0, not net8.0: this machine only has the .NET 10 runtime. Core stays net8.0.
- No plugin settings, Options page or `PluginOptionsAccessor`: everything is in the instruction.
- The instruction implements `IValidatable` (camera, the filter wheel when a named filter is in the list, and the settings), so NINA lists the problems before the sequence starts. NINA validates again as the instruction starts and fails it without a message, so `Validate()` also logs and shows an error then.
- No Moq/FluentAssertions; plugin-side code (Clone, Execute, list editor) has no unit tests because it needs NINA assemblies, so the coverage gate (90% lines) covers `NinaMultiFilterSkyFlats.Core` only.
- Not adopted from the standards: CommunityToolkit.Mvvm, `Initialize()`-time setup (there is none).
- `make check` works on this host (GNU Make 4.4.1, winget `ezwinports.make`, per-user, installer hash verified by winget, unsigned, Defender scan clean; open a new shell for PATH). It runs `dotnet format --verify-no-changes`, the document reachability check, the version check, then `scripts/check.ps1` (build + tests with a 90% Core line-coverage gate). `make help` needs grep/sed from Git for Windows on PATH.

## Compatibility surfaces
Changing these breaks users: the `MultiFilterSkyFlats` class name, the assembly and namespace name `NinaMultiFilterSkyFlats` (saved sequences store them in `$type`), its serialized properties and `FilterFlatRow`, the plugin GUID. Treat changes as breaking (minor bump while 0.x) and note them in the changelog.

## Limits
It builds NINA's `SkyFlat` with the 8-argument constructor of 3.2.0.9001; NINA's development branch has a 9-argument one (adds `ISymbolBroker`), so a newer NINA may need a plugin update. One setting set per filter row (no per-attempt changes), no OSC/Bayer awareness, the readiness frame assumes the camera's histogram mean is meaningful (no star-field or cloud check), and a filter that never becomes ready holds up the filters behind it until the surrounding Sun altitude condition ends the loop.
