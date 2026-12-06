# EightMax 5.27: the results of your PC run

The input is `EightMax-5.27-pc-results.zip`, from `Run 5.27 cash checks on this PC.bat` with build `d3f1902d4b844639`
(Windows 11, i7-13700F, with the CPU power limit reduced). The run started on 2026-12-05 and finished on 2026-12-06 at
05:59, resuming after interruptions:
* the PC restarted under full load before you reduced the power limit;
* one item 14 step stopped once (seed 5205, rbes, 440M rung) and was redone on resume.

The zip is kept unchanged in `pc-results/`. The verdicts below use the rules of `plan-5.27.json`, written before the
runs. They were computed with `tools/pf527.js` on the development machine: `growth-with-pc-limped.json` and
`rungs-with-pc-rbes.json` in `pc-results/`.

**The PC agrees with Linux exactly wherever both ran:**
* every rbes rung at 10M and 40M deals, all 5 seeds, to all digits;
* the limped-pot flops AsTh6d, AsQh6s, As8h3s and Ks9h8d.

## Item 12, R12_1: FAIL

The 164 flops were solved, and both fits were run. On the 64 held-out flops, D = MSE(estimate) − MSE(fit), with 95%
bootstrap intervals (seed 5270021):

| | Mean absolute error, points of the pot | D (×1e-4) and interval |
|---|---:|---|
| the current estimate | 5.48 | |
| fit A (50 flops) | 6.18 | −7.5 [−49.5, 31.2] |
| fit B (50 flops) | 4.62 | 23.4 [−17.6, 63.0] |

* **Verdict:** PASS needed both lower bounds above 0, and neither is.
* **The fits on their own flops:** both improve a lot (8.05 → 4.01 and 7.64 → 3.98 points). On new flops, one is worse
  than the estimate and the other better, with intervals that include 0.
* **The pattern:** this is the 5.26 benchmark's pattern again. At 50 to 64 flops, this pot's values are mostly flop
  noise.
* **Consequence:** no cash chart model takes fitted values.

## Item 14 with rbes beyond 40M deals

| rbes | R (raked) | P in the raked game | P in its own game | R14_1 |
|---|---|---|---|---|
| 140M | 0.0431 – 0.0440 | 0.1323 – 0.1339 | 0.0452 – 0.0461 | **RAKED BETTER** |
| 440M | 0.0228 – 0.0234 | 0.1252 – 0.1254 | 0.0239 – 0.0243 | **RAKED BETTER** |

* **R14_2 for rbes: a raked flop needs 10M deals.** Raked is better than plain in all five seeds at every rung, from
  10M to 440M. For comparison, the default trainer needs 140M.
* **R14_3: rbes LOWER at default's 140M and 440M rungs, in all five seeds.** The times use your PC's calibration for
  both trainers (amendment 1): 4.30 µs a deal for default and 19.88 µs for rbes, raked arm.
  * At the time of default's 440M deals (about 32 minutes on one thread), rbes is at 0.0539 – 0.0547, against 0.0958 –
    0.0967 for default.
  * At default's 40M rung, the verdict stays LOWER from the development machine's calibration. With your PC's
    calibration, rbes's first rung (10M, 199 s) comes later than default's 40M (172 s), so it is not reached there.
* **In short:** on the raked flop, rbes is better than the default trainer at every equal time and at every equal
  number of deals measured. The plain strategy stops at about 0.125 in the raked game.

## Item 11, the limped pot: UNRESOLVED

The limped pot was solved on 16 flops, one at a time, in 949 minutes: **g = 2.561, 95% interval [2.458, 2.686]**,
against the band [2.2, 2.6] around the table value 2.4. The interval neither lies inside the band nor misses it, so the
verdict is UNRESOLVED.
* **Against the reference pot:** the ratio to it on the same flops is 1.053 [1.026, 1.094], so the limped pot rakes
  about 5% more relative to its flop pot than the reference does.
* **In bb:** in a 2 bb pot the difference is small. The postflop rake measured is 0.256 bb, and the table charges 0.24.
* **Caveat:** all 16 flops stopped at the 150-iteration limit at 0.59% to 0.92% of the pot, above the 0.5% target. The
  5.20 stop rule allows this, but these are the least converged solves of item 11.

## What this changes

Nothing in the release changes: no chart model and no library. The decisions for you are the same as in
FINAL-REPORT-5.27.md, now with every value:
* **The growth factor:** 3-bet pots measure 1.86 against the table's 2.4; the limped pot is unresolved at 2.56.
* **rbes on raked flops:** whether to make rbes the trainer chosen automatically for raked flop studies. 5.27 measures
  that; it does not change it.

No percentage of GTO is stated.
