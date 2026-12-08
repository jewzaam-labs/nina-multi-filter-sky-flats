# Changelog

## 0.1.0 (unreleased)

- Filter table (panel, per NINA profile; order, min/max exposure, binning, gain, offset) and the Multi-Filter Sky Flats instruction: takes the ticked filters in table order (reversed for the evening), retrying each filter until it has its flats or the sky has passed it. Pointing, tracking and Sun limits stay with NINA's own instructions and conditions.
- Release pipeline: `make build-package` / `build-manifest` / `test-manifest` / `publish-manifest`, and a `release` workflow that tags and publishes the zip and `manifest.json` when the version is new.
- Sample sequences: the filter-table nesting, and a plugin-free morning data-collection sequence.