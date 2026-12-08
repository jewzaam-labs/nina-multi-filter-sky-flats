# CLAUDE.md - nina-sky-flat-calculator

NINA plugin "Sky Flat Planner": predicts per filter, from the Sun's elevation, when a sky-flat window opens and closes, and a sequencer instruction that takes the flats in the right order. Research and model: [docs/research.md](docs/research.md). Overview and install: [README.md](README.md). Release notes: [CHANGELOG.md](CHANGELOG.md).

## Layout
- Upstream: https://github.com/jewzaam/nina-sky-flat-calculator (Apache-2.0, chosen by the owner). Work goes through the fork `thelenorith/nina-sky-flat-calculator` and PRs.
- `src/SkyFlat.Core` (net8.0): `Model` (Patat 2006 zenith sky brightness, ASI2600MM QE/gain, photon budget, window search), `Filters` (type list + width -> passbands; name detection; no passband text entry), `Sun` (elevation, azimuth, next crossing), `Scheduler` (dusk/dawn order, wait/go/missed decision), `Pointing` (anti-solar alt/az above the horizon), `Planner` (formatted panel rows).
- `src/SkyFlat.Plugin` (net8.0-windows, NINA.Plugin 3.2.0.9001): dockable "Sky Flat Planner" panel (Imaging tab) and the sequencer instruction `PlannedSkyFlats` (category "Sky Flat Planner"). It waits on Sun elevation, optionally slews once to the anti-solar point as soon as it runs (no wait; put a wait before it if needed), takes per-filter manual Sun-elevation overrides from the panel, and runs NINA's own `SkyFlat` per filter (closed-loop exposure and saving), seeded with the predicted exposure. Settings: one file per NINA profile, `%LOCALAPPDATA%\NINA\SkyFlatPlanner\settings-<profile id>.json` (the old `settings.json` seeds a profile once). Focal ratio, site and filters come from the NINA profile when set; a blank profile (this laptop) needs them in the panel.
- Release machinery (see README "Releasing"): `scripts/ship-list.ps1` is the one list of shipped files (`SkyFlat.Plugin.dll`, `SkyFlat.Core.dll`, `LICENSE`; NINA already ships everything else) used by `install.ps1` (`make install`, NINA must be closed) and `build-package.ps1`; `build-manifest.ps1` writes `manifest.json` from `AssemblyInfo.cs` + the zip checksum; `version-check.ps1`; `publish-manifest.ps1` (local, your `gh` auth); `manifest.schema.json` is vendored from isbeorn/nina.plugin.manifests (commit ebad38e) for `make test-manifest`. `.github/workflows/release.yml` tags and publishes on merge to main when the version is new.
- Tests: `dotnet test tests/SkyFlat.Core.Tests` (net10.0). Gate: `make check`.
- Test hook: `SKYFLAT_FAKE_UTC=2026-12-02T21:55:30Z` starts the plugin clock at that instant (logged as a warning). NINA's UIA tree is shallow: drive the UI by screen coordinates and read `%LOCALAPPDATA%\NINA\Logs`.

## Verified 2026-12-02 in NINA 3.2.0.9001
Plugin loads; panel with type/width dropdowns; instruction appears in the Advanced Sequencer, ticks persist, run logs the Sun-elevation order (Ha, OIII, L at dusk) and fails fast when a filter is not in the NINA wheel list. NOT run: the slew, the wait loop against a live Sun, and NINA's SkyFlat child with a camera (NINA 3.2 has a simulator camera but no simulator filter wheel; the profile here has no filters).

Test mode (`PlannedSkyFlatsTest.cs`, logic in Core `Probe`): UI verified in NINA, preflight verified; the probe loop, the SkyFlat child with a camera and the learning step were NOT run (no hardware).

The panel's "Measure filter change time" button times real filter changes (needs the wheel connected; untested without one).

## Deviations from the standards (deliberate)
- Plugin project has `Nullable` disabled (WPF/MEF/Newtonsoft code); Core and tests have it enabled.
- Tests target net10.0, not net8.0: this machine only has the .NET 10 runtime. Core stays net8.0.
- Settings are per-profile JSON files, not `PluginOptionsAccessor`; there is no Options page.
- The view model is a static bridge (`SkyFlatPlugin.GetModel`) because the manifest, dockable and sequence item live in separate MEF containers.
- No Moq/FluentAssertions; plugin-side code (Clone, Execute, view model) has no unit tests because it needs NINA assemblies, so the coverage gate (90% lines) covers `SkyFlat.Core` only.
- Not adopted from the standards: CommunityToolkit.Mvvm view models, `Initialize()`-time model creation (the dockable and the instruction need the model before it).
- `make check` works on this host (GNU Make 4.4.1, winget `ezwinports.make`, per-user, installer hash verified by winget, unsigned, Defender scan clean; open a new shell for PATH). It runs `dotnet format --verify-no-changes`, the document reachability check, the version check, then `scripts/check.ps1` (build + tests with a 90% Core line-coverage gate). `make help` needs grep/sed from Git for Windows on PATH.

Filter table instruction (`TableSkyFlats.cs`, direction logic in Core `FlatSeek`): UI verified in NINA 3.2 (panel table, Up/Down, tick-boxes from a loaded sequence, mini view), and NINA's Sun altitude loop condition was shown to interrupt a running instruction (a wait inside a guarded set was cancelled at the threshold). The readiness frame, the NINA Sky Flat child, the pass-by logic and the interrupt of this instruction were NOT run against a camera/sky (no hardware).

## Compatibility surfaces
Changing these breaks users: the settings file schema and location, the `PlannedSkyFlats` class name and its serialized properties (saved sequences), the plugin GUID. Treat changes as breaking (minor bump while 0.x) and note them in the changelog.

Real-world calibration: [docs/validation.md](docs/validation.md) (252 real ASI2600MM twilight flats from the user's NINA logs; `KnownGoodSequenceTests` guards the calibration). Rebuilding the dataset needs the logs on the drop: extract script and Python builder were throwaway tools, outline in that doc.

## Limits
OSC / Bayer channels, learning the sky offset per user from their own flats (the shipped offset is calibrated on one user and site, mostly mornings), off-zenith brightness (model is zenith; pointing at 80 deg adds roughly 20-50% error that the closed loop absorbs), binning (enter the binned pixel size), Accuracy ~x2, worse above -5 deg (extrapolated).

