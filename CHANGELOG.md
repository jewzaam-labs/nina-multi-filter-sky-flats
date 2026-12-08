# Changelog

## 0.1.0 (unreleased)

- Filter table (panel, per NINA profile; order, min/max exposure, binning, gain, offset) and the Multi-Filter Sky Flats instruction: takes the ticked filters in table order (reversed for the evening), retrying each filter until it has its flats or the sky has passed it. Pointing, tracking and Sun limits stay with NINA's own instructions and conditions.
- The filter table follows the NINA profile: new filters are appended with defaults, filters NINA no longer lists are removed (a rename is a removal plus a new filter), and an empty filter list never changes the table.
- Release pipeline: `make build-package` / `build-manifest` / `test-manifest` / `publish-manifest`, and a `release` workflow that tags and publishes the zip and `manifest.json` when the version is new.
- Sample sequences: the filter-table nesting, and a plugin-free morning data-collection sequence.