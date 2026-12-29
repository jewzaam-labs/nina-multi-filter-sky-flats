# nina-multi-filter-sky-flats

<img src="assets/icon.png" alt="Plugin icon" width="96">

A NINA plugin with one sequencer instruction, Multi-Filter Sky Flats. It takes sky flats for a list of filters, one after another. It finishes when each filter has its flats or the sky has passed that filter.

Created-by: Claude Code

[![test](https://github.com/jewzaam-labs/nina-multi-filter-sky-flats/actions/workflows/test.yml/badge.svg)](https://github.com/jewzaam-labs/nina-multi-filter-sky-flats/actions/workflows/test.yml) [![quality](https://github.com/jewzaam-labs/nina-multi-filter-sky-flats/actions/workflows/quality.yml/badge.svg)](https://github.com/jewzaam-labs/nina-multi-filter-sky-flats/actions/workflows/quality.yml) [![reachability](https://github.com/jewzaam-labs/nina-multi-filter-sky-flats/actions/workflows/reachability.yml/badge.svg)](https://github.com/jewzaam-labs/nina-multi-filter-sky-flats/actions/workflows/reachability.yml)

## Documentation

- [User guide](docs/user-guide.md): settings and behavior.
- [Description](docs/description.md): the text NINA shows for the plugin; copied into the build by `make sync-description`.
- [Research](docs/background/research.md): early-design background on twilight sky brightness, with sources.
- [Validation data](docs/background/validation.md): early-design measurements from real morning flats.
- Icon: [SVG](assets/icon.svg) and [PNG](assets/icon.png); the manifest's `FeaturedImageURL` (NINA's plugin logo) points at the PNG at the release tag.
- [Changelog](CHANGELOG.md)
- [CLAUDE.md](CLAUDE.md): layout, and what has and has not been tested.

## Using it

The [user guide](docs/user-guide.md) covers every setting and what the instruction does while it runs.
## Installation

Needs NINA 3.2.0.9001 or newer. Once the plugin is listed in NINA's plugin manager (Plugins > Available), install it there. Until then, or for a specific version, download `NinaMultiFilterSkyFlats.<version>.zip` from the [releases](https://github.com/jewzaam-labs/nina-multi-filter-sky-flats/releases), close NINA and unpack it into `%LOCALAPPDATA%\NINA\Plugins\3.0.0\Multi-Filter Sky Flats`. From a clone, close NINA and run `make install`; `make uninstall` removes it.

## Releasing

A PR that changes the released plugin raises `AssemblyVersion` and `AssemblyFileVersion` in `src/NinaMultiFilterSkyFlats/Properties/AssemblyInfo.cs` (`X.Y.Z.0`, both the same) and adds a changelog entry. The released plugin is the source under `src/`, `docs/description.md`, `docs/user-guide.md`, `LICENSE` and the packaging scripts (`ship-list`, `build-package`, `build-manifest`); `scripts/version-check.ps1` requires the bump only when one of those changes. CI, tests, other docs and notes need none. When it is merged to `main`, the `release` workflow runs `make check`, builds the zip and `manifest.json` (version, GUID, minimum NINA version, checksum and licence come from `AssemblyInfo.cs` and the zip), validates the manifest against `scripts/manifest.schema.json` (copied from [isbeorn/nina.plugin.manifests](https://github.com/isbeorn/nina.plugin.manifests), commit ebad38e), tags `X.Y.Z.0` and publishes a GitHub release with both files. It does nothing if the tag exists.

Listing the plugin in NINA is a separate step: `make publish-manifest` pushes the manifest to a fork of `nina.plugin.manifests` at `~/source/nina.plugin.manifests` and prints the PR link, title and description to open it with. A released file is never replaced; a fix ships as a new version.

## Development

`make check` checks formatting, document reachability and the version, builds the plugin, runs the unit tests and requires 90% line coverage of `NinaMultiFilterSkyFlats.Core`. `scripts/check.ps1` runs just the build and tests. `dotnet format NinaMultiFilterSkyFlats.sln` fixes formatting.

`NinaMultiFilterSkyFlats.Core` holds the dawn and dusk logic (when a filter is not ready yet, when it has been passed, the test frame) with no NINA dependency, so it can be unit tested. `NinaMultiFilterSkyFlats` holds the instruction and its NINA glue.

## Security

The plugin stores nothing outside the sequence file, holds no personal data and makes no network calls.

## License

[Apache-2.0](LICENSE)
