# Multi-Filter Sky Flats

<!-- Created-by: Claude Code -->

A sequencer instruction that takes sky flats for a list of filters, in list order. For each filter it takes a test frame, waits until the sky suits that filter, then runs NINA's Sky Flat. If the sky has passed a filter, it skips it.

Point the mount at a flat area (anti-sunward, near zenith) with tracking off, and start the instruction when the Sun altitude suits the first filter.

[User guide](user-guide.md)
