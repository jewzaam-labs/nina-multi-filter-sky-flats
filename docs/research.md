> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# Research: predicting twilight sky-flat exposure vs Sun elevation (ASI2600MM Pro)

Date: 2026-12-02. Every fact has a URL visited in this session. Items marked UNVERIFIED are not backed by a visited primary source.

#> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# 1. Twilight sky surface brightness vs Sun depression

##> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# Primary source: Patat, Ugolnikov & Postylyakov 2006
- The correct citation is **A&A 455, 385-393 (2006)**, arXiv:astro-ph/0604128. The "A&A 451, 1115" in the brief is wrong. DOI 10.1051/0004-6361:20064992; volume and pages confirmed via Crossref <https://api.crossref.org/works/10.1051/0004-6361:20064992>; preprint <https://arxiv.org/abs/astro-ph/0604128>
- Data: zenith UBVRI (Johnson-Cousins, Vega), Paranal, 2600 m, 743 hPa. 1083 twilight flats at ζ 94-101° and 3388 standard-star frames at ζ 100-112°. Only the zenith region (|α| ≤ 40°) is used. <https://ar5iv.labs.arxiv.org/html/astro-ph/0604128>
- Fit (their Table 1): μ(ζ) = a0 + a1(ζ−95) + a2(ζ−95)², where μ is in mag arcsec⁻² and ζ is the Sun's zenith distance in degrees (ζ = 90° − h_sun). **Valid only for 95° ≤ ζ ≤ 105°, i.e. Sun at −5° to −15°.** σ is the rms about the fit. γ is the linear slope over 95-100°. Same source.

| Band | a0 | a1 (deg⁻¹) | a2 (deg⁻²) | σ (mag) | γ (mag/deg) |
|---|---|---|---|---|---|
| U | 11.78 | 1.376 | −0.039 | 0.24 | 1.23 |
| B | 11.84 | 1.411 | −0.041 | 0.12 | 1.24 |
| V | 11.84 | 1.518 | −0.057 | 0.18 | 1.14 |
| R | 11.40 | 1.567 | −0.064 | 0.29 | 1.09 |
| I | 10.93 | 1.470 | −0.062 | 0.40 | 0.94 |

- Rate in time: at Paranal at the equinox, 0.23°/min of Sun motion gives **0.28 (U) to 0.22 (I) mag arcsec⁻² min⁻¹**. Patat quotes Tyson & Gal (1993) as 0.23 ± 0.02 mag/min for all filters combined. Same source.
- Site/pressure: Paranal is 0.27 ± 0.03 mag fainter in V than CrAO (600 m, 961 hPa), which matches −2.5 log(P1/P2) = 0.28. **So brightness scales roughly with surface pressure. Sea-level sites are about 0.3 mag brighter than these numbers.** Same source.
- Colour change through twilight. Sun colours: U−B 0.13, B−V 0.65, V−R 0.52, V−I 0.81. Night sky at Paranal: −0.36, 1.03, 0.74, 1.90. U−B and V−R barely change. B−V changes significantly. V−I reddens steadily. Colours are only indicative for ζ > 102°. Single scattering falls below the night sky at ζ ≈ 99-100°, and the night-sky level is reached at ζ ≈ 105-106°. Same source.

##> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# Tyson & Gal 1993
- AJ 105, 1206, "An Exposure Guide for Taking Twilight Flatfields with Large Format CCDs". The ADS PDF timed out, so I have it only second-hand via Patat: uncalibrated CTIO data, a single rate of 0.23 mag/min, and an explanation of the decline rate that Patat calls coincidental. <https://ar5iv.labs.arxiv.org/html/astro-ph/0604128>

##> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# Brighter than −5° (narrowband flats, and LRGB at fast f-ratios, happen here): no calibrated multi-band source found
- hnsky.org has a single-night SQM-L series fitted as SQM ≈ −1.057x + 6.7489 over 0° to −12°. That gives about 12.0 at −5°, against Patat's V of 11.84. "x = Sun elevation" was inferred, not stated on the page. "Indication only", per the author. <https://hnsky.org/sqm_twilight.htm>
- ING/INT WFC fit: log10(B[photons/s/pix]) = A − 0.103·T, where T is minutes after sunset, valid for 10 < T < 35 min. A = 5.4 (U) to 6.1 (B, r, i), and A varies by ≲ 0.1 night to night. That is a factor of 2 dimming every 2.9 min. The fit is in time, not Sun elevation. <https://www.ing.iac.es/astronomy/observing/conditions/skybr/twilight.html>
- **Extrapolating Patat to h > −5° is uncertain.** At h = −2°, continuing the quadratic gives V ≈ 6.8. A line with slope a1 gives 7.3, a line with slope γ gives 8.4, and hnsky gives 8.9. That is a spread of about 2 mag.

##> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# Pointing direction (zenith vs anti-solar): gap
- FORS/VLT: twilight gradients are 2-5 % per degree under typical FORS sky-flat conditions, citing Chromey & Hasselbacher 1996, PASP 108, 944. <https://ar5iv.labs.arxiv.org/html/astro-ph/0610705>
- The "null point" usually sits near the zenith, offset toward the anti-solar side. The SkyFlats NINA plugin uses that zenith/anti-solar compromise. <https://github.com/photon1503/SkyFlats>
- **I found no tabulated zenith-vs-anti-solar brightness ratio.** Patat models only the solar meridian and tabulates zenith values only. Treat any off-zenith pointing as roughly zenith brightness, ± a few tenths of a mag (UNVERIFIED).

#> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# 2. ZWO ASI2600MM Pro
- Sensor: Sony IMX571, 6248×4176, 3.76 µm pixels, 16-bit ADC, peak QE ~91 % (mono), read noise 1.0-3.3 e⁻. HCG turns on automatically at gain 100. The minimum exposure was garbled in the manual's PDF text ("32s-2000s", probably 32 µs); it is not needed for the model. <https://www.zwoastro.com/product/new-asi2600mm-mc-pro/>, manual <https://i.zwoastro.com/zwo-website/manuals/ZWO_ASI2600_Manual_EN.pdf>
- **Full well conflict.** The original manual says 50 ke⁻. The "New ASI2600MM/MC Pro" (P25 variants) page says **73 ke⁻**. The user's model is unknown, so make full well a parameter. Same two URLs.
- **QE curve.** ZWO publishes it only as an image. Numeric data come from the Univ. of Arizona ITL report (M. Lesser, 2022-10-29). It is uncorrected for the window, and its absolute calibration may be off because of sensor placement. <https://uasal.github.io/assets/reports/ZWO_ASI2600MM_combined_report.pdf>

| nm | 350 | 400 | 420 | 450 | 500 | 550 | 600 | 650 | 700 | 750 | 800 | 850 | 900 | 950 | 1000 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| QE | .142 | .723 | .844 | .897 | .910 | .818 | .702 | .557 | .417 | .307 | .223 | .136 | .095 | .044 | .019 |

(The full report table runs from 300 nm at 10 nm steps.)
- **Gain** (same ITL report, offset 10):

| Gain setting | e⁻/ADU | Read noise (e⁻) |
|---|---|---|
| 20 | 0.60 | 3.5 |
| 60 | 0.40 | 3.5 |
| 80 | 0.32 | 3.6 |
| 100 | 0.25 | 1.6 |
| 120 | 0.20 | 1.4 |

  Linearity residual is ≤ 0.7 % from 1000 to 50000 DN. Dark current is 0.00054 e⁻/px/s at −9.6 °C, which is negligible for flats.
- ZWO gain units are 0.1 dB per step. IMX571 maximum analog gain is 36 dB (setting 360). <https://github-wiki-see.page/m/aaronwmorris/indi-allsky/wiki/Camera-Gain-Reference>
- Model: g(G) ≈ 0.60·10^(−(G−20)/200) e⁻/ADU. This reproduces the ITL rows within about 6 %, so interpolate the table where possible. At gain 0 it gives about 0.76 e⁻/ADU, and 65535·0.76 ≈ 50 ke⁻, which matches the 50 ke⁻ manual value. An AAVSO forum measurement of 0.77 at gain 0 is UNVERIFIED (403 on fetch).

#> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# 3. Filter transmission data
- **Chroma narrowband:** downloadable .txt files (plus a ZIP) for Ha, OIII and SII at 3/5/8 nm, f/3-optimized versions, Hβ, NII and HeII, at collimated, f/2, f/2.5, f/3, f/4 and f/5. <https://www.chroma.com/resources/technical-library/narrowband-astronomy-filter-f-number-data/>. Chroma LRGB (set 27101): the product page gives no numeric curves. <https://www.chroma.com/products/filters/astronomy/lrgb/>
- **Baader CMOS-optimized LRGB** (retailer copy): L 420-685 nm (98 %), R 595-690, G 490-580, B 400-510. <https://www.highpointscientific.com/baader-2-cmos-optimized-lrgb-filter-set-fclrgb-2>
- **Astronomik Deep-Sky RGB:** curve image only. Peak "typically 95 % or better". No numeric data. <https://www.astronomik.com/en/RGB-Filters/Deep-Sky-RGB/>
- **Optolong SHO:** Ha 656.3/7 nm, OIII 500.7/6.5 nm, SII 671.6/6.5 nm. Peak transmission is inconsistent on the same page (80 % vs 95 %). <https://firstlightoptics.com/narrowband/optolong-sho-narrowband-deep-sky-imaging-filters.html>
- **LICA-UCM database** (archived): measured PDF/PNG curves for Astronomik L-RGB, UHC and CLS, and Baader Ha 7 nm, OIII 8.5 nm and SII 8 nm. No Optolong, Chroma, ZWO, Antlia or Astrodon. <https://guaix.fis.ucm.es/FilterDatabase>
- **Conclusion:** box passbands (edges × peak T) are adequate. The twilight continuum is smooth over a filter width, so the band-edge error is small compared with the ±0.2-0.4 mag sky uncertainty. Use real curves only where they exist (Chroma .txt).
- The solar Hα absorption line slightly reduces sky flux in a 3 nm Hα filter. Its size is UNVERIFIED: I did not find the solar equivalent width. It is likely ≲ 10 %, which the closed-loop correction absorbs.

#> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# 4. NINA plugin development and prior art
- Stable NINA is 3.2 (3.2.0.9001). The current nightly is 3.3.0.1070. <https://nighttime-imaging.eu/download/>
- Official template: <https://github.com/isbeorn/nina.plugin.template>. It targets **.NET 10 SDK 10.0.4xx, NINA ≥ 3.3.0.1060 (nightly)** and pins `NINA.Plugin 3.3.0.1060-nightly`. The template's `MinimumNinaVersion` setting means a plugin built from it as-is requires 3.3 (my reading of getting-started.md). Its migration.md covers only moving off the old .NET 8 / 3.0 template, not targeting 3.2. Targeting stable 3.2 would need a lower package pin. That is untested inference; the SkyFlats plugin ships with MinimumApplicationVersion 3.2.0.2001, but I did not check how it is built.
- Sequencer API (template docs/sequencer.md): derive from `SequenceItem` and implement `ISequenceItem`. Export with Name/Description/Category/Icon metadata. Persist with `[JsonObject(MemberSerialization.OptIn)]` + `[JsonProperty]`. `Execute(progress, token)` must forward the token. Clone must copy every persisted property. Expressions use `[UsesExpressions]` + `[IsExpression]` partial properties. <https://github.com/isbeorn/nina.plugin.template/blob/master/docs/sequencer.md>
- **Built-in `SkyFlat` instruction is reactive, not predictive.** Source: <https://github.com/isbeorn/nina/blob/develop/NINA.Sequencer/SequenceItem/FlatDevice/SkyFlat.cs>
  - It does not use Sun altitude.
  - It searches for an exposure by bisection plus a linear ADU ratio. Defaults: target 50 %, tolerance 10 %, min 0 s, max 10 s.
  - It then fits ln(t_exp) vs time over the last 5 frames and extrapolates.
  - Fallback for a non-linear camera: k = 0.091/60 (morning) or −0.094/60 (evening) dex/s, scaled by today's twilight duration relative to a 30° latitude equinox. 0.091-0.094 dex/min ≈ 0.23 mag/min, which is the Tyson & Gal rate. That this is the origin of the constant is my inference.
- **SkyFlats plugin** (photon1503, MPL-2.0, NINA 3.2): triggers per-filter flats at configured SQM levels and re-slews to the null point. It needs an SQM device and user-chosen thresholds, so it does not predict them. <https://github.com/photon1503/SkyFlats>
- **Target Scheduler:** "The current release only supports flats taken with a flat panel device"; sky flats "might be added in a future release". <https://tcpalmer.github.io/nina-scheduler/flats.html>
- **NSTN** plugin: models the night-sky background, including twilight and the moon (after Krisciunas & Schaefer), per band, to decide when a filter is worth exposing for lights. It does not take flats, but it is the closest prior art for a per-band twilight sky model inside NINA. Its manifest is at `manifests/n/NSTN/3.0.0/manifest.json` in <https://github.com/isbeorn/nina.plugin.manifests>.
- Manifests inspected via `gh api search/code` on `isbeorn/nina.plugin.manifests`, searching "flat", "twilight", "sky flat" and "skyflat" (first page of hits, deduplicated): Flat Epoch (matches flats to lights), FasterFlats (turns off autostretch), SmartCalFrames (flat-panel only), Astraeus (remote control/automation suite), SkyFlats, NSTN, RTSP Timelapse. **None of those inspected predicts per-filter sky-flat timing from Sun elevation.** The NINA Discord and forums were not searched.

#> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# 5. Recommended model

**Inputs:** Sun elevation h (any ephemeris; NINA has one). Telescope focal ratio N, central obstruction ε, optics throughput τ_opt. Pixel p. Filter (λ_lo, λ_hi, T) or a curve. Gain G. Site pressure P (hPa). Target fraction f_t (e.g. 0.5).

1. ζ = 90° − h. Band sky brightness: μ_X(ζ) = a0 + a1(ζ−95) + a2(ζ−95)² for 95 ≤ ζ ≤ 105. For ζ < 95, use μ_X = a0 + γ_X(ζ−95) (extrapolation, flagged). Site correction: μ_X −= 2.5·log10(P/743).
2. Convert to AB: μ_AB,X = μ_X + (m_AB − m_Vega)_X. The offsets are U +0.79, B −0.09, V +0.02, R +0.21, I +0.45, at λ_eff 357.1, 434.4, 545.6, 644.2, 799.4 nm. Interpolate μ_AB(λ) linearly in λ between the bands. Source: Blanton & Roweis, Table 1. <https://ar5iv.labs.arxiv.org/html/astro-ph/0606170>
3. AB zero point: 3631 Jy (same source). With h = 6.62607015×10⁻³⁴ J s (<https://physics.nist.gov/cgi-bin/cuu/Value?h>), the photon rate is n0 = 3.631×10⁻²³ / h = **5.48×10¹⁰ photons s⁻¹ m⁻² arcsec⁻² per unit ln λ** at μ_AB = 0.
4. Per-pixel étendue: E = (206265·p/fl)² · (π/4)·D²·(1−ε²) = 206265² · p² · (π/4)(1−ε²) / N² [arcsec² m², p in m]. It depends only on N.
5. Electron rate: **S [e⁻/s/px] = n0 · E · τ_opt · ∫ 10^(−0.4 μ_AB(λ)) T(λ) QE(λ) dλ/λ**
6. Exposure: **t = f_t · ADU_full · g(G) / S**. ADU_full = 65535 minus the bias (offset). This holds if 65535·g stays below the full well; at gain 0, full well and ADC saturation coincide at about 50 ke⁻ (original model).
7. Timing: invert h(t) for a chosen exposure window. dh/dt = 0.25°/min · cos φ cos δ sin H / cos h, At the equinox near sunset this is about 0.25·cos φ °/min: 0.23 at Paranal (φ = −24.6°, as in Patat) and about 0.19 at 40°. At high latitude and near the solstices the window stretches, which is why NINA scales by twilight duration.

**Worked example** (computed with the formulas above). Assumptions: f/6, no obstruction, τ_opt = 0.9, box filters (LRGB T = 0.95 with Baader edges, narrowband T = 0.90 with Optolong widths), gain 100, 50 % of 65535 (≈ 7900 e⁻), Paranal pressure, zenith. Exposure in seconds:

| h_sun | L | R | G | B | Ha 7nm | OIII 6.5 | SII 6.5 |
|---|---|---|---|---|---|---|---|
| −1° | 0.02 | 0.12 | 0.07 | 0.04 | 1.9 | 0.8 | 2.4 |
| −2° | 0.07 | 0.33 | 0.20 | 0.11 | 5.2 | 2.3 | 6.3 |
| −3° | 0.20 | 0.90 | 0.58 | 0.35 | 14 | 7 | 17 |
| −4° | 0.59 | 2.5 | 1.7 | 1.1 | 38 | 21 | 45 |
| −5° | 1.7 | 6.7 | 4.8 | 3.3 | 102 | 61 | 119 |
| −6° | 6.4 | 26 | 18 | 12 | 404 | 227 | 469 |

The Sun elevation where t = 2 s is: L −5.1°, B −4.6°, G −4.2°, R −3.8°, OIII −1.9°, Ha −1.1°, SII −0.8°. **Dusk order: narrowband first (Sun near the horizon), then R, G, B, L.** Exposure scales as N², 1/g and 1/τ. A sea-level site makes exposures about 0.3 mag (×0.76) shorter.

#> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# 6. Expected accuracy
- Sky model scatter at a single site: σ = 0.12-0.40 mag (Patat). Site and aerosol differences add about 0.3 mag, and the ING night-to-night spread is ≲ 0.25 mag. Off-zenith pointing adds a few × 0.1 mag. ITL QE absolute calibration is "may be off". Gain is ±6 %. Filter box vs curve adds ≈ 0.1 mag.
- **Between −5° and −15° I expect a factor of about 1.5-2 on exposure (0.4-0.8 mag), my combined estimate.** At 1.1-1.5 mag/deg that is **≈ 0.3-0.7° of Sun elevation, ≈ 1.5-3 min.**
- **Above −5° the error grows with every degree, and this affects R, G and B as well as narrowband.** Their 2 s points (−3.8° to −4.6°) are also extrapolated. The slope ambiguity (γ ≈ 1.1 vs a1 ≈ 1.5 mag/deg) alone adds about 0.4 mag per degree above −5°. That makes about ±1 mag (factor ~2.5) at −2° to −3°, my estimate. No calibrated source covers this range.
- Recommendation: use the prediction to schedule when each filter's window opens and to seed the first exposure. Keep NINA's closed-loop ADU correction to refine it. Optionally learn a per-site offset Δμ from the first night's frames; this is cheap and removes most of the systematic error.

#> Reference: the plugin no longer models the sky (see the git tag `archive/sky-model` for the code that did); this document stays as the background on twilight sky brightness.

# Unverified / gaps
- Tyson & Gal 1993 not read directly (ADS timed out).
- No calibrated multi-band twilight data for h > −5°. No numeric zenith-vs-anti-solar ratio.
- Solar Hα line depth in narrowband filters not quantified.
- Full well 50 vs 73 ke⁻ depends on the camera revision.
- ZWO's own QE curve and gain chart are image-only, so ITL numbers are used.
- AAVSO gain-0 value (0.77 e/ADU) and Weihai 1.22 mag/deg come from search snippets only.
