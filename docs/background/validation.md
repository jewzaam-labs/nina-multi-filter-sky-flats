# Validation data

Created-by: Claude Code

> Early-design artifact. The plugin was first meant to automate pointing and the timing of when to take exposures. It was simplified and no longer has either responsibility; NINA's own instructions and conditions handle them. This validation and the research are mostly from exploring options in that early design and testing. Sections 1 to 6 validate the sky model that earlier versions had (git tag `archive/sky-model`). Section 7 is the C9E morning test that led to the current design. Sections 8 and 9 are the first runs of the plugin itself on a real sky (evening and morning).


## 1. Real twilight flats from the maintainer's NINA logs (2026-12-06)

Source: 470 NINA logs (2023-2026, two machines) from the drop, plus the 14 NINA profiles for the rig details. Method: every "Found exposure time at X s with histogram ADU A" event was paired with the filter and rig from the saved-file path that follows it (`...\FLAT\<telescope>+<camera>\...\FILTER_<name>_EXP_...`), the focal length from the plate-solve lines, and the Sun altitude computed with this repo's `Sun` code for the maintainer's site and US Eastern time (checked against NINA's own `CurrentSunAltitude` in 2 458 wait events: median difference -0.1 degrees, 80 % within about 0.2). Only ASI2600MM events with the Sun between -8 and +8 degrees were used: 252 frames on 28 nights, mostly mornings (C8 EdgeHD at f/7 and f/10, one C8 at f/6.3, one C9 EdgeHD, one SQA55). Raw logs are not in the repo (private); the aggregates below and the median rows in `KnownGoodSequenceTests` are.

Uncalibrated model (Patat 2006 as published, throughput 0.75): real exposures were 2.4 times longer than predicted (median real/model per filter: B 2.0, G 2.6, L 2.1, R 2.0, Ha 2.8, OIII 2.7, SII 2.9), with small scatter within a filter (0.05-0.2 dex, about 12-60 %). The model's structure holds and needs a constant:

- `Model.CalibratedSkyOffsetMag = 0.75` mag (the sky at this site is that much fainter than the Paranal fit; the whole 2.4x is not throughput).
- Narrowband effective peak transmission 0.6 instead of 0.9 (narrowband needed a further 1.5x).
- Above the horizon the model continues at 0.15 mag per degree up to +3 degrees (`MaxH`), fitted to about 50 Ha/SII frames at 0 to +3 degrees; thin data.

After calibration, per filter and Sun-altitude bin on the C8 EdgeHD at f/10, real/model medians are L 0.96, B 0.98, G 1.18, R 0.97, OIII 0.88 to 1.25, Ha 0.98 to 1.14, SII 0.73 to 1.07 (before the above-horizon slope; SII at +1.7 degrees moved to about 0.9). `CalibratedModelReproducesTheRealMedianExposures` keeps this from drifting.

Limits of this data: almost all mornings (23 evening frames, which looked about 30 % darker, too few to calibrate), one site, three SCT rigs; refractor and fast rigs (f/1.9 HyperStar, f/2.8, f/5.3) have too few ASI2600MM frames and use other cameras, so their throughput is NOT calibrated. ATR585M, AP26CC and DSLR frames were not analysed (different QE curves and ADU scales).

## 2. Maintainer's morning sequence (known-good), 2026-12-05

C8 EdgeHD at f/10, ASI2600MM, Baader filters, gain 100, no dither.

| Order | Filter | Waits until Sun altitude | Min / max exposure | Histogram target | Amount |
|---|---|---|---|---|---|
| 1-4 | L, B, G, R | -4 degrees (once, before L) | 0.5 / 10 s | 50 % | 15 each |
| 5 | O | -1 degree | 0.5 / 20 s | 40 % | 15 |
| 6-7 | H, S | +1 degree | 0.5 / 20 s | 40 % | 15 each |

The filters are named with single letters (L, B, G, R, O, H, S), so name detection accepts them. The dawn order the planner produces matches this sequence (Ha and SII are a tie). An earlier note here claimed every filter in the L, B, G, R group starts at -4 degrees; the logs show R actually runs near -2.9 degrees because the wait happens once before L, so that check was replaced by the measured-exposure test above.

`KnownGoodSequenceTests` encodes the order and the measured exposures. Do not loosen it: a failure means the model drifted.

## 3. Other cameras (same logs, 2026-12-06)

Same method as section 1 (only frames from the twilight Sky Flat routine, Sun -8 to +8 degrees), but the model is the ASI2600MM-calibrated one, so a number below is "real exposure divided by the model exposure": the value to enter as that filter's "Exposure x" on that rig. 1.0 means the model is right.

### SQA55 f/5.3 + ATR585M (mono, 2.9 um): three periods, two narrowband filter sets

Per night, the narrowband ratios step by about 2.3x between 2025-11-02 and 2025-11-18 while the broadband ratios barely move (L 0.45 to 0.50): the narrowband filters were swapped. Filters, as stated by the maintainer (the ToupTek product page returned HTTP 429 when fetched, so the widths are the maintainer's statement, not verified here): before, ToupTek SHO 7 nm, 1.25"; after, Antlia 3 nm, 1.25". The step in the data (2.3x) is what the width ratio predicts (7 / 3 = 2.33), which supports it.

Model run with the real widths (7 nm in period A, 3 nm in B and C); the number is real exposure / model exposure, i.e. the "Exposure x" for that filter:

| Period (frames, nights) | Filters | L | R | G | B | Ha | OIII | SII |
|---|---|---|---|---|---|---|---|---|
| A: 2025-09 to 2025-11-02 (78, 11) | ToupTek 7 nm | 0.47 | 0.37 | 0.56 | 0.53 | 0.33 | 0.88 | 0.23 |
| B1: 2025-11-18 to 11-28 (21, 3), before the baffle | Antlia 3 nm | 0.58 | 0.53 | 0.60 | 0.53 | 0.32 | 0.71 | 0.21 |
| B2: 2025-12-31 to 2026-02 (32, 5), after the baffle | Antlia 3 nm | 0.55 | 0.43 | 0.69 | 0.56 | 0.36 | 0.82 | 0.23 |
| C: 2026-05 to 2026-07 (49, 7), after the baffle | Antlia 3 nm | 0.67 | 0.62 | 0.78 | 0.61 | 0.50 | 1.12 | 0.30 |

- With the real widths, periods A and B agree for every narrowband line (Ha 0.33 / 0.36, OIII 0.88 / 0.81, SII 0.23 / 0.23): the camera correction stays the same across the filter swap and only the width changes. The Filters panel therefore needs the right width per filter set (3 nm for the Antlia, 7 nm for the ToupTek), and the factors above.
- The ATR585M is more sensitive than the ASI2600MM, much more so in red (R 0.4 to 0.6, SII 0.2 to 0.3) than in blue.
- Baffle (added about 2025-12-10 against reflections, dated from the maintainer's 3D-model file timestamps): the data has no nights between 2025-11-28 and 2025-12-31, so B1 and B2 straddle it. They differ by at most 10 to 20 % with mixed signs (R 0.53 to 0.43, OIII 0.71 to 0.82, L 0.58 to 0.55), inside the night-to-night scatter, and B1 is only 3 nights. So the baffle has no visible effect on the flat exposure; it would show in flat uniformity, which these logs do not measure. It also does not explain period C.
- Period C frames are real twilight sky flats. Every frame comes from NINA's twilight "Determining Sky Flat Exposure Time" routine (548 of the 549 events in the Sun -8 to +8 range; the one other, an ATR585M frame from the "Dynamic Exposure" routine, is dropped). Each night in C was taken between about 05:35 and 06:15 local time and the clock time moves with the season (06:40-07:10 in February, 05:35-06:15 in June and July) while the Sun altitude range stays the same (-4.7 to -0.1 degrees), which is what a sequence that waits on Sun altitude produces. On 2026-05-18 the R exposure reached the 10 s cap, and exposures vary night to night, which a lamp would not do. The only clearly artificial sessions in the logs are midday Flat Wizard runs (2026-02-21 at Sun +43 degrees and 2026-03-15 at +51 degrees, exposures unrelated to Sun altitude); they are outside the analysed Sun range.
- The rise in period C comes mostly from the sky. The ASI2600MM on the C8 EdgeHD, same months, shows the same pattern: broadband nightly medians relative to each camera's own baseline are 1.30 (range 1.05 to 1.55, 2 nights) in May 2026 for the ASI2600MM and 1.19 (1.06 to 1.56, 3 nights) for the ATR585M, then about 1.0 to 1.1 in June and July for both (2026-05-18, when the R exposure hit the 10 s cap, is high on both). Two different cameras being dim on the same nights points to clouds, haze or humidity (summer mornings), as the maintainer suspected; a camera offset or gain change would only move the ATR585M. Flats on cloudy nights are not marked in the logs, so they are inside every number here; medians over many nights absorb most of it, and night-to-night spread of 25 to 30 % is normal. The seven autumn 2025 nights (period A) are tight (frame quartiles within about 8 %), so clear nights look like that. Recommended single numbers for the current Antlia 3 nm filters, all nights pooled: L 0.64, R 0.56, G 0.71, B 0.58, Ha 0.47, OIII 1.02, SII 0.28.
- The ATR585M is on two device names in the logs (ASCOM ToupTek and the native one); the numbers above merge them.
### R135 f/2.8 + AP26CC (one-shot colour)

| Filter | Frames (nights) | Real / model |
|---|---|---|
| UVIR (as luminance) | 32 (15) | 3.9 |
| ALP-T (dual band, 5 nm assumed) | 32 (15) | 2.4 (1.5 if it is 3 nm) |

Exposures were 3.9x (UVIR) and 2.4x (ALP-T) the mono model: the Bayer matrix passes only part of the light to the mean the histogram is measured on, and the R135 is a fast lens. Too few frames on the SQA55 to separate camera from optics (UVIR 4.6x, ALP-T 3.3x on 2 and 3 frames). The ALP-T ratio rises from 2.3 at -3 degrees to 3.5 at -1 degrees, so its Sun-altitude slope is steeper than the model's. Filter or camera changes over the period were not checked for this rig.

### Not usable

- Canon DSLRs (XSi, SL2): no twilight sky-flat frames in the logs (only Flat Wizard sessions).
- ASI2600MM on the SQA55: 7 frames on one night.

Conclusion: a QE table plus a gain formula cannot reproduce these cameras (up to 4x off, different spectral shape, gain not logged), and equipment changes (here, a filter swap) show up as step changes. The model keeps the ASI2600MM physics and takes a measured per-filter factor (the "Exposure x" column). The better long-term fix is to learn the factor from the observer's own flats, per filter and with a date or equipment-change check, instead of typing it.

## 4. Clouds and sky conditions (2026-12-06)

The maintainer asked whether cloudy mornings explain the nights that read high. Signals per flat morning (73 mornings, both machines, 2024-2026): hourly cloud cover from the Open-Meteo historical archive for the site rounded to 0.1 degrees (ERA5 reanalysis, coarse: it misses thin cirrus), PHD2 "Lock position lost" events in the 3 hours before the flats (thick cloud, but also guiding trouble), and the star count trend inside the final target block only (never across a recentre or slew, because a new target is a different star field). Night ratio = median of that night's real/model values, each divided by the median of its camera, filter and filter-set group, so 1.0 is a typical night.

- Clouds do not make the flats dim; if anything they make them brighter. Mornings with many PHD2 star losses (30 or more in 3 h) have a median night ratio of about 0.93, clear mornings 1.04 (clear: ERA5 cloud 20 % or less; 65 mornings, quartiles 0.93 to 1.14). Spearman rank correlation of night ratio with PHD2 losses is -0.35 and with ERA5 cloud cover -0.18 (more cloud, shorter exposure): cloud-lit twilight sky is brighter. So cloudy flats move the exposure by 10 % or so in the other direction, well inside the model's accuracy; they matter for uniformity, which these logs do not measure.
- The star-count trend is not usable. It is positive on almost every night (Spearman 0.17), because the final block ends in dawn brightening and a changing altitude, which is not cloud. Not used.
- The high mornings were clear. 2026-05-18 reads 1.39 on the ASI2600MM and 1.34 on the ATR585M (R hit the 10 s cap) with 0 % ERA5 cloud and normal guiding (4 and 8 losses); 2024-10-17 reads 1.28 on a clear night too. Two cameras agreeing means the sky was dimmer, with something the cloud proxies do not see: thin cirrus, haze, smoke or pollen (May in North Carolina is pollen season) are candidates, none verified.
- Night-to-night spread is small: clear mornings sit within about 10 % either way (quartiles), with a few outliers either way (0.28 to 1.48).
- PHD2 star-loss counts are not purely cloud: 2024-09-10 has 319 losses with 3 % ERA5 cloud and a normal ratio (1.08).

Effect on the calibration: dropping the star-loss and cloudy mornings would raise the calibrated sky offset by about 0.05 mag (exposures about 5 % longer): negligible, so the shipped defaults stay. Per-night data: `cloud-nights.csv` (not in the repo).

## 5. Run-plan timings against real runs (2026-12-06)

What the plan predicts besides exposures is how long a run takes: per filter a fixed overhead (filter change, focus offset, NINA's own work), the exposure search, then the flats at exposure plus a per-frame overhead. Compared with 419 real filter blocks from the logs (72 mornings, both machines; a block = NINA's "Determining Sky Flat Exposure Time" to the last saved flat of that filter; gaps over 60 s are Sun-altitude waits the observer put in the sequence and are excluded).

| Quantity | Real (median, p10 to p90) | Plugin assumed |
|---|---|---|
| Time per frame beyond its exposure | 1.1 s (0.5 to 2.3); 1.4 s on the C8 EdgeHD rig | download 1.0 s |
| Trial exposures while finding the exposure | median 1, mean 1.8 (1 to 3) | 2 |
| Determination, start to first flat saved | 24 s (18 to 35); 29 s on the C8 EdgeHD rig | about 3 frames |
| Gap between one filter's last flat and the next determination | 3 to 4 s (the change happens inside the determination) | 10 s change + 5 s focus |
| Everything per filter that is not a frame | 18 s ATR585M rig, 24 s C8 EdgeHD rig (median over 262 blocks) | 15 s |

Run time of consecutive filters (81 runs of 3 to 8 filters, median 5.2 min, p10 to p90 3.1 to 7.7 min): real run time divided by the plugin's prediction was 1.14 (p10 to p90 0.95 to 1.29) with the old defaults, so the plan was about 14 % short. Refitted defaults (filter change 15 s + focus 5 s, download 1.1 s, 2 trial frames) give 1.04 (0.87 to 1.20); per block 1.06 (0.85 to 1.33). Those are now the defaults; saved settings with the old defaults are migrated, values the maintainer changed are kept. The per-filter fixed overhead is a bit higher on the C8 EdgeHD rig (24 s) than on the ATR585M rig (18 s): the Measure button can capture the real filter change, but the extra is NINA's own work around each filter, which the logs show for both rigs.

Window clock times depend on the Sun altitude: the computed Sun altitude matches NINA's own to about 0.1 degrees (section 1), about 30 seconds of clock time. The exposure each filter needs at a given Sun altitude is within about 20 to 40 % (sections 1 and 3).

## 6. Evening versus morning (2026-12-06)

Real/model medians with the calibrated model, split by time of day (evening = afternoon to midnight local):

| Camera | Class | Evening (frames, nights) | Morning (frames, nights) |
|---|---|---|---|
| ASI2600MM (C8 EdgeHD) | broadband | 1.08 (11, 3) | 1.05 (147, 25) |
| ASI2600MM | narrowband | 1.18 (18, 3) | 0.95 (123, 24) |
| ATR585M | both | no evening frames | 0.56 / 0.41 |
| AP26CC (R135) | broadband | 3.62 (17, 14) | 5.20 (17, 5) |
| AP26CC | narrowband | 3.43 (17, 14) | 2.33 (18, 4) |

The ASI2600MM shows no evening/morning difference in broadband and +24 % in narrowband, but that rests on 3 evening nights. The AP26CC differs in opposite directions for broadband (-30 %) and narrowband (+47 %), which points to a Sun-altitude or filter mix effect rather than a darker evening sky. There is not enough evening data to justify separate dusk and dawn calibration, so the planner uses one. What does differ is already structural (order reversed, window direction, Ha/SII reaching the horizon in the morning, a window closing as the sky darkens in the evening). Test mode now records `dusk` or `dawn` in each row, so a dusk test and a dawn test will show whether a separate factor is needed.
## 7. C9E morning test, 2026-12-08 (NINA log, native test sequence)

Rig: C9E f/10, ASI2600MM, Baader L R, 3.5/4/4 nm H O S. Morning, Sun rising, one NINA Sky Flat per filter per 0.5 degree step.

- The first waits ran with the wrong comparator and passed at once, so L was probed every ~3.8 minutes from Sun -18 to -6 degrees (about 18 probes, all "sky is too dim"). Waits were corrected at 06:46 (Sun -5.5) and the first L flat came at 06:51 (Sun -4.7). A failed NINA Sky Flat search is 20 bisection frames (about 11.7 s each at a 10 s limit) and never stops early at the maximum exposure; this is why the plugin takes one readiness frame first.
- Windows found (Sun altitude): L -4.70 to -3.33 (exposure 5.0 to 1.03 s; the L maximum was 5 s early on, so it opens earlier), R -4.05 to -1.54 (4.8 to 1.0 s), O -1.46 to +0.42 (3.7 to 10 s), H +0.26 to +5.4 (5.5 to 10 s), S -0.11 to +5.4 (5.5 to 10 s). B and G were not part of this run.
- Against the earlier sky model (real exposure / model exposure, medians): L 0.81, R 0.71, O 1.02, S 0.86, H 0.93, within about 30 percent with no re-tuning; narrowband fell from about 1.0 near 0 degrees to about 0.8 at +5 degrees.
- NINA's Sun altitude loop condition interrupted a running instruction in a separate test (a 600 s wait was cancelled when the Sun crossed the threshold, checked every 5 s).

## 8. First real-sky run of the plugin, evening 2026-12-11 (NINA log, version 0.1.10.0)

Rig: C9E f/10, ASI2600MM, Baader L R, 3.5/4/4 nm H O S; filter wheel and mount real. Version 0.1.10.0, the first release; later versions changed the passed-filter check and the status text and have not been run on a sky. Sun setting from +4.00 degrees at the start. Rows: S, H, O at 1-10 s, G, B, R, L at 1-5 s, 15 flats each, target 50 percent, tolerance 10 percent. The run was cut short at 16:41:54 when Windows restarted for an update, so G, B, R and L have no evening data yet.

| Filter | Test frame (1 s) | Exposures NINA tried | Flats | Time |
|---|---|---|---|---|
| S | mean 6457, too dim | 5.5 s (ADU 32,821) | 15 of 15 | 1 m 46 s |
| H | mean 5817, too dim | 5.5 s too dim (29,376), 6.14 s (32,540) | 15 of 15 | 2 m 04 s |
| O | mean 19,918, too dim | 5.5 s saturated, 3.25 s (62,105), 2.13 s (41,305), 1.69 s (31,530) | 15 of 15 | 1 m 18 s |
| G | mean 65,535, too bright | not reached | none | waiting |

- The Sun direction was found as setting from the altitude trend (+4.00 now, +3.14 in 5 minutes).
- With the Sun setting, the test frame uses the shortest allowed exposure (1 s). A frame that is too dim lets NINA's Sky Flat start; its first guess (half the maximum, 5.5 s) was within one or two steps of the answer for all three narrowband filters.
- G read 65,535 at 1 s from 16:40:25 (Sun about +3 degrees) and was re-checked every 13 s (1 s exposure, download and the 10 s wait) until the restart. With a 1 s minimum exposure, a broadband filter cannot start until the sky is dark enough for a 1 s frame.
- Setup before the flats, from the sequence in the same log: unpark at 15:12, tracking stopped, wait to Sun +6 (16:23), slew to Az 90 Alt 80 (30 s), camera cooled to -10 (5 m 14 s), filter change (10 s), wait to Sun +4 (16:34:45).
- Warnings in the log were ASI camera control values the camera refused at connect (white balance, gamma, overclock and similar), a PHD2 message at connect, and slow device polls. None came from the plugin.

## 9. First real-sky morning run of the plugin, 2026-12-12 (NINA log, version 0.1.10.0)

Same rig and settings as section 8, morning order L, R, B, G at 1-5 s and O, H, S at 1-10 s, 15 flats each. Sun rising from -5.99 degrees at 06:47:02; the run finished at 07:25:39.

| Filter | Waited (test frame, longest exposure) | Window opened | Flats |
|---|---|---|---|
| L | 06:47 to 06:53, 5 s mean 7,026 to 29,752 | 5 s, ADU 31,080 | 2 of 15 |
| R | 06:54 to 07:00, 5 s mean 7,953 to 29,910 | 5 s | 2 of 15 |
| B | none, first 5 s frame already 65,390 | 07:00:34 | 15 of 15 in 1 m 07 s |
| G | none, first 5 s frame 49,517 | 07:01:57 | 15 of 15 in 1 m 15 s |
| O | 07:03 to 07:11, 10 s mean 8,856 to 30,618 | 10 s | 2 of 15 |
| H | 07:20 to 07:22, 10 s mean 27,273 to 30,000 | 10 s | 2 of 15 |
| S | none, first 10 s frame 35,265 | 07:22:59 | 15 of 15 in 2 m 40 s |

- The Sun direction was found as rising (-5.99 now, -5.07 in 5 minutes).
- The wait works as designed: the test frame at the longest exposure rose steadily (about 6 to 7 percent per 17 s for L) until its mean entered the band, and the instruction started NINA's Sky Flat at that point.
- L, R, O and H stopped after 2 flats each. NINA logged `Predicted exposure 5.27 is longer than 5 - Stopping` (R 5.28; O 10.30 and H 10.76 against 10). The window opens when the longest exposure first reaches the lower edge of the band (45 percent of full scale), but the exposure that reaches the 50 percent target is slightly longer than the maximum, so NINA stops after the first flats. Version 0.1.10.0 then moved on to the next filter with the partial set. The fix (not yet tested on a sky) hands over to NINA only when the test frame has reached the 50 percent target itself.
- B, G and S were already bright at the longest exposure when their turn came, so NINA's search bisected down to an exposure inside the range and the sets finished in one pass.
- Waiting for L and R cost about 13 minutes while the sky was still too dim for 5 s; B and G were past their first usable exposures by the time they were reached, which is a consequence of the L, R, B, G order.

## 10. Evening 2026-12-16 and morning 2026-12-17 (NINA log, version 0.1.21.0)

Same rig as section 8. Version 0.1.21.0 includes the fix for section 9 (hand over to NINA's Sky Flat only when the test frame has reached the 50 percent target) and the passed-side check. Both runs finished with 15 of 15 flats for all seven filters. The flats were taken by NINA's own Sky Flat instruction.

Evening, Sun setting from +4.00 degrees at 16:36:01, order S, H, O, R, G, B, L; rows S, H, O at 1-10 s, R, G, B, L at 1-5 s; finished 17:18:42.

| Filter | Test frame | Window opened | NINA first exposure, determined ADU | Flats |
|---|---|---|---|---|
| S | 1 s mean 6,478, too dim | 16:36:04 | 5.461 s, 32,999 | 15 of 15 |
| H | 1 s mean 5,919, too dim | 16:37:54 | 6.009 s, 29,989 | 15 of 15 |
| O | 1 s mean 20,485, too dim | 16:39:52 | 1.651 s, 32,478 | 15 of 15 |
| R | 1 s mean 65,535, too bright; re-checked every 13 s for 26 min | 17:08:00 | 1.048 s, 34,681 | 15 of 15 |
| G | 1 s mean 38,974 at 17:09, too bright | 17:10:20 | 1.046 s, 34,703 | 15 of 15 |
| B | 1 s mean 50,591 at 17:11, too bright | 17:14:08 | 1.042 s, 34,736 | 15 of 15 |
| L | 1 s mean 51,296 at 17:15, too bright | 17:17:49 | 1.076 s, 34,181 | 15 of 15 |

Morning, Sun rising from -5.99 degrees at 06:50:17, order L, B, G, R, O, H, S; rows L, B, G, R at 1-5 s, O, H, S at 1-10 s; finished 07:32:53.

| Filter | Test frame at window | Window opened | NINA first exposure, determined ADU | Flats |
|---|---|---|---|---|
| L | 5 s mean 34,228, in range | 06:57:30 | 4.589 s, 33,576 | 15 of 15 |
| B | 5 s mean 34,499, in range | 07:00:16 | 4.537 s, 33,743 | 15 of 15 |
| G | 5 s mean 33,538, in range | 07:03:26 | 4.715 s, 33,479 | 15 of 15 |
| R | 5 s mean 40,649, too bright (passed side) | 07:05:19 | 3.832 s, 33,882 | 15 of 15 |
| O | 10 s mean 33,440, in range | 07:15:57 | 9.396 s, 33,406 | 15 of 15 |
| H | 10 s mean 32,959, in range | 07:27:20 | 9.836 s, 32,769 | 15 of 15 |
| S | 10 s mean 42,213, too bright (passed side) | 07:30:31 | 7.684 s, 32,867 | 15 of 15 |

- No `Predicted exposure ... Stopping` line appeared. The morning L, R, O and H sets that stopped at 2 of 15 in section 9 completed.
- In the evening, S, H and O started from a too-dim 1 s frame and NINA's first guess (5.5 s at the 10 s maximum) found the exposure. Broadband filters waited until the 1 s frame fell below the band, as in section 8.
- Morning waits: L 7 minutes, then B, G and R in turn with 1 to 3 minutes between windows; O waited about 9 minutes after R, H about 9 minutes after O.
- The only error in the log was the flat panel reporting disconnected before the run (16:24); it is unrelated to the plugin.
