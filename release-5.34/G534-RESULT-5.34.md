# EightMax 5.34: G534 and the retest, decided from your chart check

**G534 PASSES. The retest of UTG Raise 2, BB Call 1 PASSES.**

Both were decided by the rules of `plan-5.34.json`, which was committed before any reference flop was drawn or solved and
has no amendment. The data:
* your chart-check zip (1,440 solves, `pc-results/EightMax-5.34-chart-check-results.zip`);
* your round-2 zip of 5.33 (896 solves, `release-5.33/pc-results/EightMax-5.33-round2-results.zip`).

**Nothing is shown first yet.** The plan shows pf-5.31-fs-v1 first only if F1 to F6 pass **and** G534 passes. G534 now
passes, but rule F4 of 5.33 is still not decided (below). The 5.18 chart stays the default for six-max 25 bb.

No percentage of GTO follows from any of this.

## How the numbers were made

Every number and verdict comes from the raw `num` and `den` of every solve, computed twice:
* with the shipped tool, `tools/pf534.js g534`: all 36 of its checks pass;
* with the separate Python and numpy recomputation, `validation/5.34/check/g534check.py`: all 53 of its checks pass.

The two agree on every number to a relative 3.5e-15, and on every verdict. The plan asks for 1e-9.

**Checks before any verdict:**
* both kits match their manifests;
* each pot folder of both zips holds exactly its results, nothing missing and nothing extra;
* every result belongs to its job (pot and flop);
* `num` and `den` hold 169 finite values for both players;
* the round-2 record of each pot equals the chart-check kit's;
* the same bootstrap resamples are used for every pot.

The evidence is in `pc-results/chart-check-check/`.

## Part 1: G534

Each pot compares two errors against the fresh reference (164 random flops of refset-5.34-v1 at R1's ranges):
* **Estimate:** the error of the 5.18 estimate.
* **Set value:** the error of the round-2 value, the mean of set 1 and set 2.

The errors are MSE × 10⁴, as in F1. Gain = estimate − set value; the 95% bounds come from 2,000 resamples of the
reference flops, the same resample for every pot.

| Pot | Share of deals (R1) | Estimate | Set value | Gain [95%] |
|---|---:|---:|---:|---|
| BTN Raise 2, BB Call 1 | 7.3% | 32.49 | 4.06 | 28.43 [19.43, 37.35] |
| CO Raise 2, BB Call 1 | 6.8% | 36.86 | 4.33 | 32.53 [19.79, 45.87] |
| SB Limp, BB Check | 6.6% | 46.57 | 7.26 | 39.30 [22.98, 55.63] |
| SB Raise 3, BB Call 2 | 6.5% | 86.19 | 7.98 | 78.21 [53.64, 103.34] |
| HJ Raise 2, BB Call 1 | 6.1% | 29.24 | 4.15 | 25.09 [15.31, 35.01] |
| SB Limp, BB Raise 3, SB Call 2 | 3.1% | 86.36 | 7.23 | 79.13 [65.74, 91.71] |
| UTG Raise 2, SB Call 1.5 | 1.0% | 62.56 | 5.08 | 57.48 [43.34, 72.47] |

**The rule:**
1. **The pooled gain**, weighted by share of deals, is **44.18 [36.41, 52.17]**. Its lower bound is above 0:
   **holds.**
2. **No pot has a gain below 0.** The smallest is HJ Raise 2, BB Call 1 at 25.09: **holds.**

**G534 PASSES. No pot lost ground.**

**Reported, not deciding:**
* **V11 and A11 pass in all 7 pots.** The smallest lower bounds are D1 15.24 and D2 11.86, both in HJ Raise 2,
  BB Call 1.
* **Pooled gain with one set alone:** set 1 alone 43.48 [36.06, 50.98]; set 2 alone 40.94 [32.26, 50.22].
* **In plain numbers:** the typical error per hand class (root mean square, in % of the pot):
  * the 5.18 estimate: 5.4% to 9.3%;
  * the round-2 values: 2.0% to 2.8%.

  These errors are measured against 164 flops, so they include the reference's own sampling noise.
* **Before measuring, I gave G534 a 99.7% chance of passing** if the true gain was what Stage A measured. On the Stage
  A data, at chart E's ranges, the pooled gain was 41.64 with a lower bound of 27.46. The two are not directly
  comparable: the ranges and the reference flops differ.

## Part 2: the retest of UTG Raise 2, BB Call 1 (3.6% of deals)

292 solves at its R1 ranges: set 1, set 2 and the same 164 fresh flops. MSE × 10⁴:
* **Errors:** the estimate 36.29; set 1 5.05; set 2 7.27.
* **V11:**
  * D1 = 31.24 [16.55, 46.23];
  * D2 = 29.01 [13.65, 44.72];
  * both lower bounds are above 0: **passes**.
* **A11:** MSE(set 1, set 2) = 7.59, below the smaller of 38.11 and 42.66: **passes**.

**The retest PASSES.** In Stage A, at chart E's ranges against the 5.26 reference, it had failed by a hair: the lower
bound of D2 was −0.50e-4.

**This was a second attempt.** A pot with no true gain passes it with a chance of at most about 2.5%, and at least one
of the two attempts with a chance of at most about 5%. The bootstrap is approximate, so these figures are approximate
too.

## What follows, by the rules fixed before measuring

* **G534 passes.** The chart pf-5.31-fs-v1 is shown first only if F1 to F6 pass and G534 passes. In 5.33, these passed:
  * F1, with UTG Raise 2, BB Call 1 keeping the 5.18 estimate;
  * F2, F3, F5 and F6.

  5.33 named F4 as the one rule not met. **F4 is still not decided.**
  * F4 asks whether the ranges have settled. It compares chart R2, built from these round-2 values, with R1.
  * No chart was built in 5.34, so F4 cannot be decided yet.
  * The chart stays selectable and is not shown first. Building R2 and deciding F4 is work for a later release, on
    your word.
* **The retest passes.** UTG Raise 2, BB Call 1 is a candidate for correction in a later chart, under a new chart
  model identifier. pf-5.31-fs-v1 is not changed.

## What this does not show

* **The reference is a sample.** 164 flops stand in for all flops. They leave out 20.4% of the flop weight: the 5.26
  reference flops and the flops of flopset-5.32-v1.
* **The flop solver has its own error.** Each solve stops at 0.5% of the pot or 150 iterations. One of the 1,440
  stopped at 0.528% (`pc-results/CHECK-5.34-chart-check-results.md`).
* **The bootstrap is approximate.**
* **The scope is limited:** the values are those of flop solves at R1's ranges in six-max 25 bb. They say nothing
  about any other stack, table size or chart.
