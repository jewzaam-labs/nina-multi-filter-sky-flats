# nina-sky-flat-calculator

NINA plugin for sky flats with several filters: one sequencer instruction, **Multi-Filter Sky Flats**, holding an ordered list of your filters (each with its own exposure limits, binning, gain and offset) that takes them in that order and does not return until each has its flats or the sky has passed it.

[![test](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/test.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/test.yml) [![quality](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/quality.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/quality.yml) [![reachability](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/reachability.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/reachability.yml)

## Documentation

- [Research](docs/research.md): how twilight sky brightness behaves, with sources (the plugin no longer models it; kept as reference).
- [Validation data](docs/validation.md): measurements from real morning and evening flats, including the sky model that earlier versions had.
- [Changelog](CHANGELOG.md)
- [CLAUDE.md](CLAUDE.md): layout, what was verified and what was not.

## How it works

One sequencer instruction, **Multi-Filter Sky Flats** (category "Multi-Filter Sky Flats"). It holds an ordered list of filters, and everything it needs is in the instruction and saved in the sequence:

- **Settings:** flats per filter, histogram target and tolerance, Evening, Dither.
- **One row per filter:** Run on/off, min and max exposure, binning (1x1 to 4x4), gain and offset (a greyed "(camera)" means the camera's own setting), Up, Down and Remove. Switch a row off to skip it and keep its settings; Remove deletes it.
- **Add filter:** pick from the NINA profile's filters. A new row starts from that filter's Flat Wizard values in the profile (exposure limits, binning, gain, offset), once; the row is independent afterwards, so changing the Flat Wizard later does not change your sky flats. With no filters in the profile the list offers "(current filter)", which takes flats without changing filters.
- **Order:** the list is the morning order; tick **Evening** and it runs bottom to top.

For each filter that is switched on, in order:
1. One readiness frame (the longest exposure in the morning, the shortest in the evening). While the sky is not ready for that filter (morning: even the longest exposure is too dim; evening: even the shortest is too bright) it waits and checks again.
2. NINA's own Sky Flat takes the flats with that row's limits, binning, gain and offset.
3. If NINA finds no exposure because the sky has already passed the filter (too bright in the morning, too dim in the evening), it moves on to the next filter.

It does **not** manage pointing or tracking and has no Sun logic. Bound it with NINA's own "Loop until Sun Altitude" condition on the instruction set it sits in: NINA checks that condition every few seconds and cancels the running instruction when it fails. Precede it with "Wait if Sun Altitude" and your own slew, guiding and tracking steps. A filter in the list that is no longer in the NINA wheel list fails the instruction at the start with its name. `sequences/multi-filter-flats-morning.json` shows the nesting and `scripts/new-table-sequence.ps1` writes others (`-Evening` for the evening, rows as `Name:min:max:bin:on`). `sequences/c9e-sky-flat-test-native.json` is a morning data-collection sequence using only NINA's own instructions (no plugin); `scripts/new-native-test-sequence.ps1` writes others.
## Installation

Requires NINA 3.2.0.9001 or newer. Once the plugin is listed in NINA's plugin manager (Plugins > Available), install it there. Until then, or for a specific version, download `SkyFlat.Plugin.<version>.zip` from the [releases](https://github.com/jewzaam/nina-sky-flat-calculator/releases), close NINA and unpack it into `%LOCALAPPDATA%\NINA\Plugins\3.0.0\Multi-Filter Sky Flats`. From a clone, close NINA and run `make install` (`make uninstall` removes it).

## Releasing

Bump `AssemblyVersion` and `AssemblyFileVersion` (`X.Y.Z.0`, kept equal) in `src/SkyFlat.Plugin/Properties/AssemblyInfo.cs` and add the changelog entry in a PR. Merging to `main` runs the `release` workflow: full `make check`, zip, `manifest.json` (version, GUID, minimum NINA version, checksum and licence from `AssemblyInfo.cs` and the zip), schema validation against the vendored `scripts/manifest.schema.json` (from [isbeorn/nina.plugin.manifests](https://github.com/isbeorn/nina.plugin.manifests), commit ebad38e), tag `X.Y.Z.0` and a GitHub release with both files. It skips when the tag exists. Then, with your own `gh` login and a clone of your fork of `nina.plugin.manifests` at `~/source/nina.plugin.manifests`, run `make publish-manifest` to open the manifest PR that lists the plugin in NINA. Released assets are never replaced: a fix is a new version.

## Development

`make check` checks formatting, document reachability and the version, builds the plugin, runs the unit tests and enforces 90% line coverage on `SkyFlat.Core` (`scripts/check.ps1` does the build and tests step on its own). `dotnet format SkyFlat.sln` applies formatting. The direction logic (what "not ready" and "passed" mean at dawn and dusk, the table order) lives in `SkyFlat.Core` with no NINA dependency so it is unit tested; `SkyFlat.Plugin` holds only NINA glue and the instruction.

## Security

The plugin stores nothing outside the sequence file, holds no personal data, and makes no network calls.

## License

[Apache-2.0](LICENSE)