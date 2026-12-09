# Multi-Filter Sky Flats: user guide

The instruction goes down the list of filters that are switched on. For each one it changes the filter, takes one test frame, and waits (retrying every 10 seconds) until the sky is right for that filter. Then NINA's Sky Flat takes the flats. If the sky has gone past the filter, it logs a warning and moves to the next one.

The test frame uses the filter's longest exposure while the Sun is rising and the shortest while it is setting. The instruction decides which way the Sun is going each time it starts.

Put the instruction in an instruction set with "Loop for iterations" set to 1, or NINA repeats it. Add a "Loop until Sun Altitude" condition to stop it at the end of twilight. [sequences/multi-filter-flats-morning.json](../sequences/multi-filter-flats-morning.json) is an example.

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
| Gain, Offset | Empty uses the camera setting. |

Add filter lists the filters in the NINA profile that are not in the list yet. A new row starts from that filter's Flat Wizard settings and is independent afterwards. Filters that are not in the filter wheel list are skipped with a warning. Without a filter wheel, add "(current filter)" while the list is empty. It takes flats with whatever filter is in place and cannot be combined with named filters.

## Order

Order the list by the exposure each filter needs. For evening flats, before imaging, put the filter needing the longest exposure first and the shortest last. For morning flats, the reverse. A tool such as the Exposure Calculator plugin can help rank your filters.

For one rig on one morning, see [validation.md](validation.md).
