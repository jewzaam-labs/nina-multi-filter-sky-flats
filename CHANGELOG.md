# Changelog

## 0.1.0 (unreleased)

- Model calibrated against 252 real twilight flats (docs/validation.md): sky offset 0.75 mag, narrowband effective peak 0.6, shallow extension to +3 degrees above the horizon.
- Per-filter "Exposure x" correction for other cameras (measured values for the ATR585M and AP26CC in docs/validation.md); ALPT is recognised as a dual-band filter.
- Run-plan timing defaults fitted to 419 real filter blocks: change 15 s + focus 5 s, download 1.1 s (plan was 14 % short).
- Filter names H, O and S are recognised as Ha, OIII and SII.

- Sky Flat Planner panel: per-filter Sun-elevation windows, run plan with filter change timing, per-filter manual windows, per-NINA-profile settings.
- Planned Sky Flats sequencer instruction: ordered by Sun elevation, optional single slew to the anti-solar point.
