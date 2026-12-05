# Validation data

## User's morning sky-flat sequence (known-good), 2026-12-05

C8 EdgeHD at f/10, ASI2600MM, Baader LRGB and narrowband, gain 100, no dither. This sequence works in practice; the user has no raw frames, so it is the only real-world reference.

| Order | Filter | Waits until Sun altitude | Min / max exposure | Histogram target | Amount |
|---|---|---|---|---|---|
| 1-4 | L, B, G, R | -4 degrees | 0.5 / 10 s | 50 % | 15 each |
| 5 | O | -1 degree | 0.5 / 20 s | 40 % | 15 |
| 6-7 | H, S | +1 degree | 0.5 / 20 s | 40 % | 15 each |

What the model says about it (uncalibrated, throughput 0.75): every start altitude lies inside the model window for that filter, the predicted exposure at each start is inside the user's limits (L 1.4 s, B 2.6 s, G 4.1 s, R 6.0 s, O 2.5 s, H and S about 2.8 s), and the dawn order the planner produces is the same order. The model cannot say anything above 0 degrees (it holds the horizon value), so H and S at +1 degree are only checked against that cap. The model would allow starting earlier (L about -5.6, narrowband about -2 to -3 with the 20 s cap); the user starts later, with more margin.

[KnownGoodSequenceTests](../tests/SkyFlat.Core.Tests/KnownGoodSequenceTests.cs) encodes these facts. Do not loosen it: a failure means the model drifted.