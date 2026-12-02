# CLAUDE.md - sky-flat-calculator

NINA plugin "Sky Flat Planner": predicts per filter, from the Sun's elevation alone, when a sky-flat window opens and closes. Research and model: `docs/research.md`.

## Layout
- `src/SkyFlat.Core` (net8.0): `Model` (Patat 2006 zenith sky brightness, ASI2600MM QE/gain, photon budget, window search), `Sun` (elevation, next crossing), `Planner` (formatted per-filter rows).
- `src/SkyFlat.Plugin` (net8.0-windows, NINA.Plugin 3.2.0.9001): dockable "Sky Flat Planner" panel in the Imaging tab. Settings persist to `%LOCALAPPDATA%\NINA\SkyFlatPlanner\settings.json`. Focal ratio, site and filter list come from the NINA profile when set; a blank NINA profile (as on this laptop) needs them entered in the panel.
- `scripts/deploy.ps1`: builds and copies to `%LOCALAPPDATA%\NINA\Plugins\3.0.0\Sky Flat Planner`. Close NINA first (locked DLLs).
- Tests: `dotnet test tests/SkyFlat.Core.Tests` (net10.0).

## Verified 2026-12-02 in NINA 3.2.0.9001
Plugin loads, panel shows in Imaging tab, Add filter / Recalculate work by mouse click, settings persist, table is logged as `SkyFlat: ...`. NINA's UIA tree is shallow: no AutomationIds are visible, so drive the panel by screen coordinates or check the log.

## Limits (not built)
OSC / Bayer channels, a Sequencer instruction (wait for window), learning the sky offset from real flats, anti-solar pointing. Model is a zenith estimate, ~x2 accuracy, worse above -5 deg (extrapolated).
