# nina-sky-flat-calculator

A NINA plugin with one sequencer instruction, Multi-Filter Sky Flats. It takes sky flats for a list of filters, one after another, and does not return until each filter has its flats or the sky is past that filter.

[![test](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/test.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/test.yml) [![quality](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/quality.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/quality.yml) [![reachability](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/reachability.yml/badge.svg)](https://github.com/jewzaam/nina-sky-flat-calculator/actions/workflows/reachability.yml)

## Documentation

- [User guide](docs/user-guide.md): settings and behavior.
- [Description](docs/description.md): the text NINA shows for the plugin; copied into the build by `make sync-description`.
- [Research](docs/research.md): twilight sky brightness and the sources for it. Earlier versions of the plugin modelled the sky; this is the background for that.
- [Validation data](docs/validation.md): measurements from real morning flats.
- [Changelog](CHANGELOG.md)
- [CLAUDE.md](CLAUDE.md): layout, and what has and has not been tested.

## Using it

The [user guide](docs/user-guide.md) covers setup, every setting, what the instruction does while it runs and what to do when something goes wrong. Sample sequences are in `sequences/`; `scripts/new-table-sequence.ps1` writes others.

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
