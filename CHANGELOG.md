# Changelog

## 0.1.0 (unreleased)

- Sky Flats (filter table) instruction and the panel's ordered filter table (per-filter min/max exposure, binning, gain/offset): one instruction takes every ticked filter in table order, retrying each until it has its flats or the sky has passed it; Sun limits, slewing and guiding stay with NINA's own instructions and conditions. Settings gain a `FlatTable` list (additive).
- Release pipeline: `make build-package` / `build-manifest` / `test-manifest` / `publish-manifest`, and a `release` workflow that tags and publishes the zip and `manifest.json` when the version is new.
- Model calibrated against 252 real twilight flats (docs/validation.md): sky offset 0.75 mag, narrowband effective peak 0.6, shallow extension to +3 degrees above the horizon.
- Per-filter "Exposure x" correction for other cameras (measured values for the ATR585M and AP26CC in docs/validation.md); ALPT is recognised as a dual-band filter.
- Test mode in Planned Sky Flats: one flat per ticked filter on a Sun-altitude or time cadence through a Sun range that defaults to the ticked filters' windows plus 1 degree (overridable), results to a CSV, optional learning of the per-filter Exposure x.
- Run-plan timing defaults fitted to 419 real filter blocks: change 15 s + focus 5 s, download 1.1 s (plan was 14 % short).
- Filter names H, O and S are recognised as Ha, OIII and SII.

- Sky Flat Planner panel: per-filter Sun-elevation windows, run plan with filter change timing, per-filter manual windows, per-NINA-profile settings.
- Planned Sky Flats sequencer instruction: ordered by Sun elevation, optional single slew to the anti-solar point.
