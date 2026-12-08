# Multi-Filter Sky Flats: user guide

This is a NINA plugin that adds one instruction to the Advanced Sequencer. The instruction takes sky flats for a list of filters, one filter after another. For each filter it waits until the sky is bright enough (or dark enough), takes the flats, and moves on to the next filter.

It does not slew the mount, start tracking or guide. You do that with NINA's own instructions, before it.

Status: it has been run in NINA with the simulator camera and the manual filter wheel. It has not been run on a real sky yet. Treat the first real run as a test and watch it.

## What you need

- NINA 3.2.0.9001 or newer.
- A camera. A filter wheel is optional. Without one, use the "(current filter)" row described below.
- A mount that is already pointed at a good flat area and tracking, or whatever you normally do for sky flats. The plugin does not do this part.

## Install

Open Plugins > Available in NINA and install Multi-Filter Sky Flats, once it is listed there. Until then, download `SkyFlat.Plugin.<version>.zip` from the [releases page](https://github.com/jewzaam/nina-sky-flat-calculator/releases), close NINA and unpack it into `%LOCALAPPDATA%\NINA\Plugins\3.0.0\Multi-Filter Sky Flats`. From a clone, close NINA and run `make install`.

The instruction then appears in the Advanced Sequencer, in the category "Multi-Filter Sky Flats".

## Set it up in a sequence

The instruction needs two loop conditions around it, and you add the slew and tracking steps yourself. A morning sequence looks like this:

1. Put your own steps first: unpark, slew to the flat area, start tracking, stop guiding if you guide.
2. Add "Wait if Sun Altitude". The wait stays in place while its comparison is true. In the morning use `<` and an altitude such as -6, which waits while the Sun is below -6 degrees. In the evening use `>` and an altitude such as -4, which waits while the Sun is above -4 degrees.
3. Add an instruction set (for example "Sequential Instruction Set") and put Multi-Filter Sky Flats inside it.
4. On that instruction set, add two loop conditions:
   - "Loop for iterations" set to 1.
   - "Loop until Sun Altitude". In the morning use `>` and an altitude such as 4, which ends the set once the Sun is above 4 degrees. In the evening use `<` and an altitude such as -12.
5. Put your own end steps after it: park, warm the camera, and so on.

Both loop conditions are needed. NINA repeats an instruction set until any one of its conditions fails. Without "Loop for iterations" set to 1, the set would take every filter's flats again as long as the Sun is still in range. Without "Loop until Sun Altitude", nothing stops the instruction if a filter never gets its flats. NINA checks that condition every few seconds and cancels the instruction when it fails.

The folder `sequences` in the repository has a ready morning example, `multi-filter-flats-morning.json`. You can open it in NINA and change it. `scripts/new-table-sequence.ps1` writes new ones for your own filters and altitudes.

## The instruction's settings

| Setting | What it does |
|---|---|
| Flats per filter | How many flats to take for each filter. 1 to 500. |
| Histogram target % | The average brightness the flats should reach, as a percent of the full range. 5 to 95. 50 is a common choice. |
| Tolerance % | How far from the target a flat may be and still count. 1 to 50. With a target of 50 and a tolerance of 10, the average has to be between 45% and 55%. |
| Dither | Move the guider between flats, the same as NINA's own Sky Flat. |

## The filter list

Each row in the list is one filter, with its own settings:

| Column | What it does |
|---|---|
| Run | On or off. An off row is skipped, and its settings stay for next time. |
| Name | The filter's name, as in your NINA filter wheel list. |
| Min s, Max s | The shortest and longest exposure you accept for this filter, in seconds. NINA's Sky Flat looks for an exposure between these two. If the sky needs something outside them, it takes no flats for that filter. 0 is allowed for the minimum. |
| Bin | 1x1 to 4x4. |
| Gain, Offset | Leave empty to use the camera's own setting. The grey "(camera)" shows when a box is empty. |
| Up, Down, Remove | Move the row, or delete it. |

Below the list, pick a filter in the drop-down and press Add filter. The drop-down lists the filters in your NINA profile that are not in the list yet. A new row starts with the values from that filter's Flat Wizard settings in the profile (exposure limits, binning, gain, offset). After that the row is yours. Changing the Flat Wizard later does not change it.

If your profile has no filters, the drop-down offers "(current filter)". Use that row alone to take flats without changing filters.

## What happens when it runs

The instruction goes through the rows that are switched on, from top to bottom. It does not reorder them. For each one:

1. It changes to the filter.
2. It takes one test frame. If the Sun is rising, the test frame uses the row's longest exposure. If the Sun is setting, it uses the shortest. The instruction works out which way the Sun is moving once, at the start of every run, from NINA's own Sun altitude now and five minutes from now at your profile's site.
3. If the test frame says the sky is not ready, it waits 10 seconds and tries again. "Not ready" means the Sun is rising and even the longest exposure is too dim, or the Sun is setting and even the shortest exposure is too bright.
4. When the sky is ready, NINA's Sky Flat takes the flats. It finds the exposure that hits your target, then keeps adjusting it as the sky changes. The flats are saved the way NINA always saves them, as FLAT images.
5. If NINA's Sky Flat finds no exposure because the sky has gone past this filter (too bright while the Sun is rising, too dim while it is setting), the instruction logs it, shows a warning, and goes on to the next filter.

The test frame is there for speed. When NINA's Sky Flat cannot find an exposure it takes about 20 frames before it gives up. Waiting on one short test frame costs much less.

## Choosing the order

The list order is the order the filters run, and you decide it. Filters that work in a darker sky go first when the Sun is rising, and last when it is setting. Wide filters such as luminance usually open before red, red before narrowband.

Here is the order from one morning with a C9.25 EdgeHD at f/10 and an ASI2600MM, with the Sun altitude at which each filter gave usable exposures between 0.01 and 5 s (broadband) or 10 s (narrowband):

| Filter | Sun altitude |
|---|---|
| L | -4.7 to -3.3 |
| R | -4.1 to -1.5 |
| O | -1.5 to +0.4 |
| H | +0.3 to +5.4 |
| S | -0.1 to +5.4 |

This is one rig on one morning. Your numbers depend on your filters, your f-ratio, your camera, the clouds and your site. Run it once and look at the log to see where your own filters work. The details are in [validation.md](validation.md).

The two Sun altitudes in your loop condition and wait are your choice too. Make the start early enough that your first filter is ready when the instruction begins, and the end late enough for your last filter to finish.

## Messages you may see

| Message | Meaning |
|---|---|
| Skipping filters not in the NINA filter wheel list: X (a warning) | A row names a filter that is not in the wheel list. The row is skipped and the others run. If none of the rows match, the instruction is marked skipped. |
| connect the filter wheel | The list names filters and the wheel is not connected. The instruction fails. |
| the current-filter row cannot be mixed with named filters | Use "(current filter)" alone, or remove it. |
| Sky flats: X passed by the sky, no flats (a warning) | This filter's window was already over when its turn came. |
| every filter was already passed by the sky, no flats were taken | No filter got any flats. The instruction fails. |
| X: 3 attempts in a row measured nothing | The camera or capture is failing. Look at the NINA log. |
| Sky flats not taken: X (a warning) | The Sun condition ended the run before these filters were reached. |

## The NINA log

Every run writes lines that start with `SkyFlat:` to the NINA log (`%LOCALAPPDATA%\NINA\Logs`). They show the direction ("Sun rising" or "Sun setting"), the filters in order, each test frame and what it measured, how many flats each filter got, and a one-line summary at the end.

## Limits

- It does not point or track the mount, and it does not check for clouds or stars in the frames.
- A filter that never becomes ready holds up the filters after it until the Sun condition ends the loop. Put the filters that open first at the top.
- Each row has one set of exposure limits, binning, gain and offset for the whole run.

## If something goes wrong

- The flats are taken twice: "Loop for iterations" is missing or is not 1.
- Nothing happens and the sequence sits at the wait: check the comparison. "Wait if Sun Altitude" with `<` waits while the Sun is below the number.
- The instruction waits on one filter for a long time: the sky has not reached that filter's window yet, or the Min s and Max s range does not cover what the sky needs. Check the order, and the range against the log.
- A filter gets no flats and the log says the sky passed it: its window was over before its turn. Move it earlier in the list, or start the sequence earlier.
- It fails with "connect the filter wheel": connect the wheel in Equipment first.


