# Changelog

<!-- Created-by: Claude Code -->

## 0.1.25.0

- The plugin has an icon (`assets/icon.svg`, `assets/icon.png`). The manifest sets `FeaturedImageURL` to the PNG at this version's tag, so NINA shows it as the plugin logo.

## 0.1.24.0

- Each filter row has an optional Target % column. Empty uses the instruction's histogram target and shows it in grey. The row's target is used for the test frame band, the hand-over check and NINA's Sky Flat. Saved sequences without the property load as empty. A row value outside 5 to 95 fails validation with the filter name. The log shows the target used per filter.

## 0.1.23.0

- A test frame that comes back empty now fails the instruction with "the test frame was not captured" instead of a null reference error. A cancelled run still cancels quietly.
- The plugin author is now "Naveen Malik (jewzaam)" (assembly company and manifest Author).
- Flats per filter, target percent, tolerance percent and dither raise property change notifications, so edits show at once in the Mini Sequencer view.

## 0.1.22.0

- The user guide links the validation notes at their new location, `docs/background/`. No behavior change.

## 0.1.21.0

- The test frame now has to reach the histogram target before NINA's Sky Flat is started: in the morning the mean must have risen to the target, in the evening fallen to it. Before, the window opened at the lower edge of the band (45 percent), where NINA needs an exposure past the maximum for its 50 percent target and stops after 2 flats. That happened for L, R, O and H in the first morning run (0.1.10.0, 2 of 15 flats each).
- A readiness frame on the passed side is judged from its own mean: the exposure that would reach the target is estimated and compared with the min-max range, and the second frame at the other end of the range is taken only when the first is saturated or close to the limit.

## 0.1.20.0

- CI: the automated-review check runs only when a review is submitted or dismissed. Before, it also ran on every push and failed at once because the review did not exist yet; that failed run stayed in the checks list after a later run passed. With no run until the review arrives, the required check shows as pending and one run decides.

## 0.1.19.0

- CI: the automated-review workflow was invalid (GitHub has no workflow trigger for resolving a review thread) and never ran. The trigger is removed; the check runs on pushes, review submissions and ready-for-review, and is re-run by hand after a thread is resolved.

## 0.1.18.0

- CI: the `automated-review` check (from the standards repo) requires the automated PR review at the head commit and no unresolved critical or important review thread.

## 0.1.17.0

- **Breaking:** the assemblies, namespaces, solution and zip are renamed from SkyFlat.* to NinaMultiFilterSkyFlats (the zip is NinaMultiFilterSkyFlats.<version>.zip). The plugin GUID is unchanged. Sequences saved before this version store the old assembly name in `$type` and no longer load: in the saved sequence file, replace `SkyFlat.Plugin` with `NinaMultiFilterSkyFlats`.
- Log lines start with `MultiFilterSkyFlats:` (not `SkyFlat:`, which reads like NINA's own instruction) and every notification starts with `Multi-Filter Sky Flats:`.
- The repository moved to the jewzaam-labs organization; links follow it.
- Removed the sample sequences, the scripts that generated them and the `.agent` notes.

## 0.1.15.0

- Docs reworded as static documentation, with attribution to Claude Code (hidden in the guide, description and changelog, visible in the README, research and validation). Research and validation are marked as early-design artifacts.
- A filter that is not in the wheel list warns and the run continues (as before); the guide now says so.

## 0.1.14.0

- The repository is renamed to nina-multi-filter-sky-flats to match the plugin. Links in the plugin metadata, the manifest scripts and the docs use the new name.

## 0.1.13.0

- A filter is skipped as passed only after a test frame at the far end of its exposure range agrees. Before, the last frame of NINA's failed search decided it, which could skip a filter the sky had not passed, and a filter already past its window cost a full search.
- A filter that gets fewer flats than asked now says so (warning and notification).
- The start check now refuses a filter listed twice and gain or offset below -1, and says which row. Both failed before, a duplicate with a raw exception and a bad gain with a camera error mid-run. An unnamed row is still skipped like a filter that is not in the wheel list. A profile location of 0, 0 only warns. A run no longer changes when rows are edited while it runs.
- The failure after a run with no flats names the Sun direction and each filter's outcome, and also covers filters skipped for not being in the wheel list.
- Min exposure 0 is raised to 0.01 s for NINA's Sky Flat, so its search never asks the camera for microseconds.
- Release: the GitHub release is created as a draft and published after its assets are checked, the checkout keeps no credentials, restores are locked, the manifest check tools are pinned, and the manifest is submitted under the folder layout the manifests repository asks for. The version check requires a higher version, not just a different one.
- Workflow actions updated, still pinned by commit: checkout 7.0.1, setup-dotnet 6.1.0, setup-python 7.1.0.
## 0.1.10.0

- Multi-Filter Sky Flats instruction (put it in an instruction set with "Loop for iterations" 1 and "Loop until Sun Altitude"): an ordered list of filters inside the instruction, each with its own exposure limits, binning, gain, offset and a Run switch. It takes them in list order and retries each filter until it has its flats or the sky has passed it. Pointing, tracking and Sun limits stay with NINA's own instructions and conditions. Nothing is stored outside the sequence. A new row starts from the filter's Flat Wizard values in the NINA profile.
- Release pipeline: `make build-package` / `build-manifest` / `test-manifest` / `publish-manifest`, and a `release` workflow that tags and publishes the zip and `manifest.json` when the version is new.
- Sample sequences: the instruction's nesting, and a morning data-collection sequence that uses no plugin.