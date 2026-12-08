# nina-sky-flat-calculator

[![test](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/test.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/test.yml) [![quality](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/quality.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/quality.yml) [![reachability](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/reachability.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/reachability.yml)

NINA plugin that predicts, from the Sun's elevation, when each filter's sky-flat window opens and closes, and takes the flats in the right order.

## Documentation

- [Research and model](docs/research.md): sources, formulas and expected accuracy.
- [Validation data](docs/validation.md): a known-good real morning sequence the model is checked against.
- [Changelog](CHANGELOG.md)
- [CLAUDE.md](CLAUDE.md): layout, test hooks and what was verified.

## Overview

- **Sky Flat Planner panel** (Imaging tab): per filter, the Sun elevation where its window opens and closes, plus a simulated run plan (order, flats per filter, filter change and focus overhead). Filters are picked from a type list (no passband entry); any filter's window can be overridden with your own Sun elevations.
- **Sky Flats (filter table) instruction** (Sequencer, category "Sky Flat Planner"): the simple one. The panel keeps an ordered table of your filters (min/max exposure, binning, gain/offset; new NINA filters are appended with defaults and start unticked). The instruction takes the ticked filters in table order (the table is the morning order; tick **Evening** for the reverse) and does not return until each has its flats or the sky has passed it. It does not manage pointing or tracking and has no Sun logic: put it in an instruction set with NINA's own "Loop until Sun Altitude" condition (which interrupts it when the Sun gets there), preceded by "Wait if Sun Altitude" and your own slew and guiding steps. For each filter it takes one readiness frame (longest exposure in the morning, shortest in the evening) and waits while the sky is not ready; then NINA's Sky Flat takes the flats; if that finds no exposure because the sky is already past the filter (too bright in the morning, too dim in the evening) it moves on. See `sequences/table-flats-morning.json` for the nesting; `scripts/new-table-sequence.ps1` writes others.
- **Planned Sky Flats instruction** (Sequencer, category "Sky Flat Planner"): waits on Sun elevation, changes filters in plan order, optionally slews once to the anti-solar point, and runs NINA's own Sky Flat for each filter.
- The model is a zenith estimate, accurate to about a factor of 2 (worse above -5 degrees); NINA's closed-loop exposure does the final tuning.

## Installation

Requires NINA 3.2.0.9001 or newer. Once the plugin is listed in NINA's plugin manager (Plugins > Available), install it there. Until then, or for a specific version, download `SkyFlat.Plugin.<version>.zip` from the [releases](https://github.com/jewzaam/nina-sky-flat-calculator/releases), close NINA and unpack it into `%LOCALAPPDATA%\NINA\Plugins\3.0.0\Sky Flat Planner`. From a clone, close NINA and run `make install` (`make uninstall` removes it).

## Releasing

Bump `AssemblyVersion` and `AssemblyFileVersion` (`X.Y.Z.0`, kept equal) in `src/SkyFlat.Plugin/Properties/AssemblyInfo.cs` and add the changelog entry in a PR. Merging to `main` runs the `release` workflow: full `make check`, zip, `manifest.json` (version, GUID, minimum NINA version, checksum and licence from `AssemblyInfo.cs` and the zip), schema validation against the vendored `scripts/manifest.schema.json` (from [isbeorn/nina.plugin.manifests](https://github.com/isbeorn/nina.plugin.manifests), commit ebad38e), tag `X.Y.Z.0` and a GitHub release with both files. It skips when the tag exists. Then, with your own `gh` login and a clone of your fork of `nina.plugin.manifests` at `~/source/nina.plugin.manifests`, run `make publish-manifest` to open the manifest PR that lists the plugin in NINA. Released assets are never replaced: a fix is a new version.

## Usage

1. Open the Sky Flat Planner panel (Imaging tab). Set the focal ratio, pixel size and site if your NINA profile does not have them, and pick each filter's type (and width for narrowband).
2. Optional: connect the filter wheel and press "Measure filter change time" so the plan uses real times.
3. In the Advanced Sequencer add "Planned Sky Flats", tick the filters, and optionally turn on "Slew to anti-solar point".

4. Test mode (optional, ahead of a run): tick one to three filters, turn on "Test mode" and let the instruction run through twilight. It takes one flat per ticked filter every 0.5 degrees of Sun altitude (or every N seconds), as snapshots, and writes `%LOCALAPPDATA%\NINA\SkyFlatPlanner\tests\test-<date>.csv` (time, filter, Sun altitude, exposure NINA settled on, model exposure, ratio, seconds taken; no site data). With "Update Exposure x from the test" on, each filter's correction is multiplied by its measured real/model ratio when at least 3 probes were usable. The Sun range it covers defaults to the ticked filters' configured windows (model or your manual Sun from/to) widened by 1 degree each side, so it also samples just outside them; type two altitudes in the instruction to override it (for example +5 and -12 for a broad data set). Place it earlier in the sequence than the run, for the same twilight. Without the plugin installed, `sequences/c9e-sky-flat-test-native.json` does the same with NINA's own instructions (C9E at f/10, all seven filters, morning): for each 0.5 degree Sun step a "Wait if Sun Altitude <" (waits while the Sun is below the step) followed by one Sky Flat per filter whose window contains that altitude; `-Dusk` writes the evening version with `>`. `scripts/new-native-test-sequence.ps1` writes one for other filters, windows and step sizes; filters are matched by name, so load it with the profile that has them.

Settings are saved per NINA profile under `%LOCALAPPDATA%\NINA\SkyFlatPlanner\`.

## Development

`make check` checks formatting, document reachability and the version, builds the plugin, runs the unit tests and enforces 90% line coverage on `SkyFlat.Core` (`scripts/check.ps1` does the build and tests step on its own). The sky model, scheduler and planner live in `SkyFlat.Core` with no NINA dependency so they are unit tested; `SkyFlat.Plugin` holds only NINA glue. `dotnet format SkyFlat.sln` applies formatting.

## Security

The plugin reads and writes only its own settings files, writes no personal data (site coordinates stay out of the NINA log), and makes no network calls.

## License

[Apache-2.0](LICENSE)