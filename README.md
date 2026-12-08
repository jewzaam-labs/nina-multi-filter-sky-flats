# nina-sky-flat-calculator

A NINA plugin with one sequencer instruction, Multi-Filter Sky Flats. It takes sky flats for a list of filters, one after another, and does not return until each filter has its flats or the sky is past that filter.

[![test](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/test.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/test.yml) [![quality](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/quality.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/quality.yml) [![reachability](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/reachability.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/reachability.yml)

## Documentation

- [Research](docs/research.md): twilight sky brightness and the sources for it. Earlier versions of the plugin modelled the sky; this is the background for that.
- [Validation data](docs/validation.md): measurements from real morning flats.
- [Changelog](CHANGELOG.md)
- [CLAUDE.md](CLAUDE.md): layout, and what has and has not been tested.

## Using it

Add Multi-Filter Sky Flats to the Advanced Sequencer. The filter list and all settings live in the instruction and are saved with the sequence. The plugin stores nothing else.

Settings at the top: flats per filter, histogram target and tolerance (percent), Dither.

Each row is one filter. It has a Run switch, min and max exposure in seconds, binning, gain and offset, and Up, Down and Remove buttons. An empty gain or offset shows "(camera)" and uses the camera's setting. Turn Run off to skip a row and keep its settings.

Add filter lists the filters in the NINA profile that are not in the list yet. A new row is filled once from that filter's Flat Wizard settings in the profile and does not follow later changes to the Flat Wizard. If the profile has no filters, the list offers "(current filter)", which takes flats with whatever filter is in place.

The instruction runs the rows top to bottom, so you set the order. Put the filters that need the darkest sky first when the Sun is rising and last when it is setting. At the start of a run it works out from NINA's Sun altitude whether the Sun is rising or setting; it uses that only for the test frame and for deciding that the sky is past a filter, never for the order.

For each filter that is switched on, in order:

1. It takes a test frame, at the longest exposure while the Sun is rising and the shortest while it is setting. While that frame says the sky is not ready (rising: still too dim at the longest exposure; setting: still too bright at the shortest) it waits 10 seconds and tries again.
2. NINA's Sky Flat takes the flats with the row's settings.
3. If NINA cannot find an exposure because the sky is already past the filter (too bright while the Sun is rising, too dim while it is setting), the instruction goes on to the next filter.

A filter that is not in the NINA wheel list is skipped with a warning. If the wheel is not connected the instruction stops, unless the only row is "(current filter)".

The instruction does not manage pointing or tracking. Put it in an instruction set with two loop conditions: "Loop for iterations" set to 1, and "Loop until Sun Altitude". NINA repeats an instruction set until any of its conditions fails, so without the iteration count it would take all the flats again while the Sun is still in range. NINA checks the Sun condition every few seconds and cancels the instruction when it fails. Add "Wait if Sun Altitude" and your own slew, guiding and tracking steps before it. `sequences/multi-filter-flats-morning.json` shows the layout, and `scripts/new-table-sequence.ps1` writes others (`-Evening` for the evening; rows are `Name:min:max:bin:on`).

`sequences/c9e-sky-flat-test-native.json` collects morning data using only NINA's own instructions, with no plugin. `scripts/new-native-test-sequence.ps1` writes others.

## Installation

Needs NINA 3.2.0.9001 or newer. Once the plugin is listed in NINA's plugin manager (Plugins > Available), install it there. Until then, or for a specific version, download `SkyFlat.Plugin.<version>.zip` from the [releases](https://github.com/jewzaam/nina-sky-flat-calculator/releases), close NINA and unpack it into `%LOCALAPPDATA%\NINA\Plugins\3.0.0\Multi-Filter Sky Flats`. From a clone, close NINA and run `make install`; `make uninstall` removes it.

## Releasing

Raise `AssemblyVersion` and `AssemblyFileVersion` in `src/SkyFlat.Plugin/Properties/AssemblyInfo.cs` (`X.Y.Z.0`, both the same) and add a changelog entry in a PR. When it is merged to `main`, the `release` workflow runs `make check`, builds the zip and `manifest.json` (version, GUID, minimum NINA version, checksum and licence come from `AssemblyInfo.cs` and the zip), validates the manifest against `scripts/manifest.schema.json` (copied from [isbeorn/nina.plugin.manifests](https://github.com/isbeorn/nina.plugin.manifests), commit ebad38e), tags `X.Y.Z.0` and publishes a GitHub release with both files. It does nothing if the tag exists.

To list the plugin in NINA, run `make publish-manifest` yourself. It uses your `gh` login and your fork of `nina.plugin.manifests` at `~/source/nina.plugin.manifests`, and opens the manifest PR. Never replace a released file; fix it with a new version.

## Development

`make check` checks formatting, document reachability and the version, builds the plugin, runs the unit tests and requires 90% line coverage of `SkyFlat.Core`. `scripts/check.ps1` runs just the build and tests. `dotnet format SkyFlat.sln` fixes formatting.

`SkyFlat.Core` holds the dawn and dusk logic (when a filter is not ready yet, when it has been passed, the test frame) with no NINA dependency, so it can be unit tested. `SkyFlat.Plugin` holds the instruction and its NINA glue.

## Security

The plugin stores nothing outside the sequence file, holds no personal data, and makes no network calls.

## License

[Apache-2.0](LICENSE)