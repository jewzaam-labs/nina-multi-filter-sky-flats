# Changelog

## 0.1.10 (unreleased)

- Multi-Filter Sky Flats instruction (put it in an instruction set with "Loop for iterations" 1 and "Loop until Sun Altitude"): an ordered list of filters inside the instruction, each with its own exposure limits, binning, gain, offset and a Run switch. It takes them in list order and retries each filter until it has its flats or the sky has passed it. Pointing, tracking and Sun limits stay with NINA's own instructions and conditions. Nothing is stored outside the sequence. A new row starts from the filter's Flat Wizard values in the NINA profile.
- Release pipeline: `make build-package` / `build-manifest` / `test-manifest` / `publish-manifest`, and a `release` workflow that tags and publishes the zip and `manifest.json` when the version is new.
- Sample sequences: the instruction's nesting, and a morning data-collection sequence that uses no plugin.