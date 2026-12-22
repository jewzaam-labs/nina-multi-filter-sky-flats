# Multi-Filter Sky Flats: user guide

<!-- Created-by: Claude Code -->

The instruction goes down the list of filters that are switched on. For each one it changes the filter, takes one test frame, and takes another every 10 seconds until the sky suits that filter. Then NINA's Sky Flat takes the flats. If the sky has passed the filter, it logs a warning and moves to the next one. It decides a filter is passed only after a test frame at the other end of its exposure range agrees.

The test frame uses the filter's longest exposure while the Sun is rising and the shortest while it is setting. It works out which way the Sun is moving each time it starts, from the observatory location in the NINA profile.

Put the instruction in an instruction set with "Loop for iterations" set to 1, or NINA repeats it. Add a "Loop until Sun Altitude" condition to stop it at the end of twilight.

## Settings

| Setting | Meaning |
|---|---|
| Flats per filter | 1 to 500. |
| Histogram target % | Mean level to aim for, 5 to 95. |
| Tolerance % | Allowed distance from the target, 1 to 50. |
| Dither | Dither between flats. |

## Filters

| Column | Meaning |
|---|---|
| Run | Off skips the row and keeps its settings. |
| Min s, Max s | Exposure range for this filter. |
| Bin | 1x1 to 4x4. |
| Target % | Histogram target for this filter, 5 to 95. Empty uses the instruction's Histogram target %. |
| Gain, Offset | Empty uses the camera setting. |

Add filter lists the filters in the NINA profile that are not in the list yet. A new row starts from that filter's Flat Wizard settings and is independent afterwards. A filter that is not in the filter wheel list raises a warning and is skipped; the run continues with the others. Without a filter wheel, add "(current filter)" while the list is empty. It takes flats with whatever filter is in place and cannot be combined with named filters.

## Order

Order the list by the exposure each filter needs. For evening flats, before imaging, put the longest exposure first and the shortest last. For morning flats, reverse that. The Exposure Calculator plugin can help rank the filters.

Measurements from one rig on one morning: [validation.md](background/validation.md).
