# Validation data

## 1. Real twilight flats from the user's NINA logs (2026-12-06)

Source: 470 NINA logs (2023-2026, two machines) from the drop, plus the 14 NINA profiles for the rig details. Method: every "Found exposure time at X s with histogram ADU A" event was paired with the filter and rig from the saved-file path that follows it (`...\FLAT\<telescope>+<camera>\...\FILTER_<name>_EXP_...`), the focal length from the plate-solve lines, and the Sun altitude computed with this repo's `Sun` code for the user's site and US Eastern time (checked against NINA's own `CurrentSunAltitude` in 2 458 wait events: median difference -0.1 degrees, 80 % within about 0.2). Only ASI2600MM events with the Sun between -8 and +8 degrees were used: **252 frames on 28 nights, mostly mornings** (C8 EdgeHD at f/7 and f/10, one C8 at f/6.3, one C9 EdgeHD, one SQA55). Raw logs are not in the repo (private); the aggregates below and the median rows in `KnownGoodSequenceTests` are.

Uncalibrated model (Patat 2006 as published, throughput 0.75): **real exposures were 2.4 times longer than predicted** (median real/model per filter: B 2.0, G 2.6, L 2.1, R 2.0, Ha 2.8, OIII 2.7, SII 2.9), with small scatter within a filter (0.05-0.2 dex, about 12-60 %). So the model's structure holds and it needs a constant:

- `Model.CalibratedSkyOffsetMag = 0.75` mag (the sky at this site is that much fainter than the Paranal fit; the whole 2.4x is not throughput).
- Narrowband effective peak transmission 0.6 instead of 0.9 (narrowband needed a further 1.5x).
- Above the horizon the model continues at 0.15 mag per degree up to +3 degrees (`MaxH`), fitted to about 50 Ha/SII frames at 0 to +3 degrees; thin data.

After calibration, per filter and Sun-altitude bin on the C8 EdgeHD at f/10, real/model medians are L 0.96, B 0.98, G 1.18, R 0.97, OIII 0.88 to 1.25, Ha 0.98 to 1.14, SII 0.73 to 1.07 (before the above-horizon slope; SII at +1.7 degrees moved to about 0.9). `CalibratedModelReproducesTheRealMedianExposures` keeps this from drifting.

Limits of this data: almost all mornings (23 evening frames, which looked about 30 % darker, too few to calibrate), one site, three SCT rigs; refractor and fast rigs (f/1.9 HyperStar, f/2.8, f/5.3) have too few ASI2600MM frames and use other cameras, so their throughput is NOT calibrated. ATR585M, AP26CC and DSLR frames were not analysed (different QE curves and ADU scales).

## 2. User's morning sequence (known-good), 2026-12-05

C8 EdgeHD at f/10, ASI2600MM, Baader filters, gain 100, no dither.

| Order | Filter | Waits until Sun altitude | Min / max exposure | Histogram target | Amount |
|---|---|---|---|---|---|
| 1-4 | L, B, G, R | -4 degrees (once, before L) | 0.5 / 10 s | 50 % | 15 each |
| 5 | O | -1 degree | 0.5 / 20 s | 40 % | 15 |
| 6-7 | H, S | +1 degree | 0.5 / 20 s | 40 % | 15 each |

The filters are named with single letters (L, B, G, R, O, H, S), so name detection accepts them. The dawn order the planner produces matches this sequence (Ha and SII are a tie). An earlier note here claimed every filter in the L, B, G, R group starts at -4 degrees; the logs show R actually runs near -2.9 degrees because the wait happens once before L, so that check was replaced by the measured-exposure test above.

`KnownGoodSequenceTests` encodes the order and the measured exposures. Do not loosen it: a failure means the model drifted.

## 3. Other cameras (same logs, 2026-12-06)

Same method as section 1, but the model is the ASI2600MM-calibrated one, so a number below is "real exposure divided by the model exposure": **the value to enter as that filter's "Exposure x" on that rig**. 1.0 means the model is right.

| Rig | Filter | Frames (nights) | Real / model |
|---|---|---|---|
| SQA55 f/5.3 + ATR585M (mono, 2.9 um) | L | 25 | 0.55 |
| | R | 27 | 0.42 |
| | G | 26 | 0.60 |
| | B | 25 | 0.55 |
| | H (Ha, 3.5 nm assumed) | 25 | 0.37 |
| | O (OIII, 4 nm assumed) | 27 | 0.94 |
| | S (SII, 4 nm assumed) | 25 | 0.28 |
| R135 f/2.8 + AP26CC (OSC) | UVIR (as luminance) | 32 | 3.9 |
| | ALPT (dual band, 5 nm assumed) | 32 | 2.4 (1.5 if it is 3 nm) |

- **ATR585M** (180 frames over 26 nights, Sun -5 to 0 degrees, the camera appears under two device names in the logs): stable across Sun altitude (broadband 0.55 at -5..-2, narrowband 0.42 at -1..0) and across nights (per-night median 0.38 / 0.54 / 0.82, min / median / max). It is simply more sensitive than the ASI2600MM at the logged gain, and much more so in red (R 0.42, SII 0.28, Ha 0.37) than in blue/green, which a QE table for the IMX585 would explain. The logs do not record this camera's gain, so the factors hold for whatever gain it was run at. The narrowband widths of this rig's filters are not in the logs either.
- **AP26CC** (one-shot colour): exposures were 3.9x (UVIR) and 2.4x (ALP-T, 5 nm assumed) the mono-camera model: the Bayer matrix passes only part of the light to the mean the histogram is measured on, and the R135 is a fast lens. Too few frames on the SQA55 to separate camera from optics (UVIR 4.6x, ALP-T 3.3x on 2 and 3 frames). The ALP-T ratio rises from 2.3 at -3 degrees to 3.5 at -1 degrees, so its Sun-altitude slope is steeper than the model's.
- **Canon DSLRs** (XSi, SL2): no twilight sky-flat frames in the logs (only Flat Wizard sessions), so there is nothing to calibrate from.
- **ASI2600MM on the SQA55**: 7 frames on one night, too few.

Conclusion: a QE table plus a gain formula cannot reproduce these cameras (up to 4x off, spectral shape different, gain not logged). The model keeps the ASI2600MM physics and takes a measured per-filter factor; the Exposure x column holds it. The better long-term fix is to learn the factor from the user's own flats (from the NINA logs, or from the first closed-loop result of a run) instead of typing it.