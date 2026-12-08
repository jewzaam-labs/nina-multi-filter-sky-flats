# Multi-Filter Sky Flats

One sequencer instruction that takes sky flats for a list of filters, in list order.

For each filter it takes a test frame and waits until the sky is right for that filter, then takes the flats with NINA's Sky Flat. If the sky has gone past a filter, it skips it and moves on to the next.

Before you start it:

- Point the mount at a good flat area (anti-sunward, near zenith) with tracking off.
- Start the instruction when the Sun altitude suits your first filter.

Order the list by the exposure each filter needs. For evening flats, before imaging, put the filter needing the longest exposure first and the shortest last. For morning flats, the reverse. A tool such as the Exposure Calculator plugin can help rank your filters.

More detail: [user guide](user-guide.md).
