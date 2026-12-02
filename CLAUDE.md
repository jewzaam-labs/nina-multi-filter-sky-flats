# CLAUDE.md - sky-flat-calculator

NINA plugin "Sky Flat Planner": predicts per filter, from the Sun's elevation, when a sky-flat window opens and closes, and a sequencer instruction that takes the flats in the right order. Research and model: `docs/research.md`.

## Layout
- `src/SkyFlat.Core` (net8.0): `Model` (Patat 2006 zenith sky brightness, ASI2600MM QE/gain, photon budget, window search), `Filters` (type list + width -> passbands; name detection; no passband text entry), `Sun` (elevation, azimuth, next crossing), `Scheduler` (dusk/dawn order, wait/go/missed decision), `Pointing` (anti-solar alt/az above the horizon), `Planner` (formatted panel rows).
- `src/SkyFlat.Plugin` (net8.0-windows, NINA.Plugin 3.2.0.9001): dockable "Sky Flat Planner" panel (Imaging tab) and the sequencer instruction `PlannedSkyFlats` (category "Sky Flat Planner"). It waits on Sun elevation, optionally pre-slews (starts when the Sun is within 1 deg of the first window), takes per-filter manual Sun-elevation overrides from the panel, and runs NINA's own `SkyFlat` per filter (closed-loop exposure and saving), seeded with the predicted exposure. Settings: one file per NINA profile, `%LOCALAPPDATA%\NINA\SkyFlatPlanner\settings-<profile id>.json` (the old `settings.json` seeds a profile once). Focal ratio, site and filters come from the NINA profile when set; a blank profile (this laptop) needs them in the panel.
- `scripts/deploy.ps1`: builds and copies to `%LOCALAPPDATA%\NINA\Plugins\3.0.0\Sky Flat Planner`. Close NINA first (locked DLLs).
- Tests: `dotnet test tests/SkyFlat.Core.Tests` (net10.0).
- Test hook: `SKYFLAT_FAKE_UTC=2026-12-02T21:55:30Z` starts the plugin clock at that instant (logged as a warning). NINA's UIA tree is shallow: drive the UI by screen coordinates and read `%LOCALAPPDATA%\NINA\Logs`.

## Verified 2026-12-02 in NINA 3.2.0.9001
Plugin loads; panel with type/width dropdowns; instruction appears in the Advanced Sequencer, ticks persist, run logs the Sun-elevation order (Ha, OIII, L at dusk) and fails fast when a filter is not in the NINA wheel list. NOT run: the slew, the wait loop against a live Sun, and NINA's SkyFlat child with a camera (NINA 3.2 has a simulator camera but no simulator filter wheel; the profile here has no filters).

The panel's "Measure filter change time" button times real filter changes (needs the wheel connected; untested without one).

## Limits
OSC / Bayer channels, learning the sky offset from real flats, off-zenith brightness (model is zenith; pointing at 80 deg adds roughly 20-50% error that the closed loop absorbs), binning (enter the binned pixel size), Accuracy ~x2, worse above -5 deg (extrapolated).

