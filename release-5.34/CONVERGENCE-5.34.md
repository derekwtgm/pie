# EightMax 5.34: the chart check of pf-5.31-fs-v1

**Status: nothing is decided yet.** Check G534 (part 1) needs two zips from your PC:

* `EightMax-5.33-round2-results.zip`, the set values. It arrived during 5.34, after `plan-5.34.json` was committed, and
  is filed and checked (`release-5.33/pc-results/CHECK-5.33-round2-results.md`): complete, 896 of 896 solves;
* `EightMax-5.34-chart-check-results.zip`, the fresh reference, from the launcher of this release. It has not arrived.

The retest of UTG Raise 2, BB Call 1 (part 2) needs the second zip only. Until G534 is decided,
pf-5.31-fs-v1 is not shown first. The 5.18 chart stays the default, and "5.33 flop solves (experimental)" stays
selectable for six-max 25 bb. The page is the page of 5.33.

This document records:

* the method;
* everything stated before any flop of 5.34 was solved;
* how the analysis was checked before any real data exists.

## Why

Stage A (5.33, step 1) measured the solved values against the 5.18 estimate at the ranges of chart E. On 6 of the 7
corrected pots they beat it. The round-1 chart R1 then moved the ranges of all 7 corrected pots by 2.1 to 8.1 times the
twin difference (rule F4 of 5.33). At the new ranges, the values have not been tested against random flops. G534 does
that, with flops that no earlier step used.

## Order of work

1. `plan-5.34.json` was committed first (`f73ec6f`), before any flop was drawn or solved and before any statement of
   power. Your round-2 zip has not arrived; when it does, it is opened only after that commit, as you asked.
2. The fresh reference flops were then drawn, together with:
   * the kit records,
   * the runtime estimate,
   * the power statement,
   * the chance statement of the retest.

   These were committed in `release-5.34/before-measuring/` (`f85e538`), before any solve of 5.34.
3. The development machine's timing solves came after that (the first 6 jobs of each pot, `devtimes.json`). Those
   solves are for timing only, and none of them enters a verdict.

The plan has no amendment.

## The fresh reference: refset-5.34-v1

| | |
|---|---|
| flops | 164 flop classes, distinct |
| drawn as | the 5.26 reference was drawn: weighted by the number of flops in each class, Efraimidis-Spirakis keys u^(1/w), the 164 largest |
| generator | mulberry32, seed 5340001 (fixed in the plan) |
| over | `EM.flopsAll()` in its order, with the excluded classes removed first |
| excluded | the 164 reference flops of 5.26 and the 128 flops of flopset-5.32-v1: 292 of 1,755 classes, 20.4% of the flop weight |
| texture | 138 unpaired, 26 paired; 99 two-tone, 57 rainbow, 8 monotone; A-high 38, K-high 32, Q-high 22, J-high 20, T-high 21, 9-high or lower 31 |
| file | `source/tools/kit534c/refflops.json` (SHA-256 `5ac2339f…`), drawn twice with the same bytes |

Because 20.4% of the flop weight is excluded, the reference stands for the other 79.6%. This limit is stated beside
every number.

## Part 1: check G534

**Pots:** the 7 corrected pots of pf-5.31-fs-v1, each at its round-1 (R1) record. The records are copied unchanged
from the round-2 kit. Making them again with `references()` on R1 gives them exactly.

| order | pot | share of deals at R1 |
|---:|---|---:|
| 1 | BTN Raise 2, BB Call 1 | 7.31% |
| 2 | CO Raise 2, BB Call 1 | 6.83% |
| 3 | SB Limp, BB Check | 6.60% |
| 4 | SB Raise 3, BB Call 2 | 6.50% |
| 5 | HJ Raise 2, BB Call 1 | 6.10% |
| 6 | SB Limp, BB Raise 3, SB Call 2 | 3.12% |
| 7 | UTG Raise 2, SB Call 1.5 | 0.98% |
| | the 7 together | 37.44% |

**Values compared, per pot p:**

* **u1, u2:** the set 1 and set 2 values from your round-2 zip (flopset-5.32-v1, at R1's ranges), each aggregated with
  its flop weights. u is their mean: the value the round-2 chart would carry.
* **uR:** the mean over the 164 fresh reference flops, each with weight 1.
* **e:** the 5.18 estimate at R1's ranges.

**Error:** MSE is weighted by the share of each class and its reach, averaged over the two players, as in F1.

**The rule.**

* Gain per pot: g_p = MSE(e, uR) − MSE(u, uR).
* Pooled gain: G = Σ s_p g_p / Σ s_p, with the R1 shares s_p.

**G534 passes if and only if both of these hold:**

1. the bootstrap 95% lower bound of G is above 0. The bootstrap uses the F1 resamples: mulberry32(5300002), 2,000
   resamples of the 164 reference flops, and the same resample for every pot;
2. no pot has a point gain below 0.

There is **no verdict** in any of these cases:

* a solve is missing;
* a file does not match its manifest;
* a result does not belong to its job;
* a value is not finite;
* the round-2 record of a pot differs from the kit's;
* the shipped tool and the independent Python recomputation disagree by more than 1e-9 or on a verdict.

**Reported, not deciding:**

* per pot, V11 and A11 exactly as in F1;
* per pot, g_p with its bounds;
* G computed with u1 alone and with u2 alone;
* the pots that lost ground.

**Disclosed:** the squared error is convex. So the gain with the mean u is at least the mean of the gains with u1 and
with u2. This is why G with u1 alone and with u2 alone is reported beside G.

**Consequence (fixed in the plan):**

* G534 is a gate. pf-5.31-fs-v1 is shown first only if F1 to F6 pass **and** G534 passes.
* The release that files round 2 does not show the chart first until G534 is decided.
* If G534 fails, the chart stays selectable and experimental, and the report names the pots that lost ground and by
  how much.
* If there is no verdict, nothing is shown first.

### How likely G534 is to pass if the true gain is what Stage A measured (stated before measuring)

**99.7% (1,000 simulated references; Monte Carlo standard error 0.2 points).**

| | |
|---|---|
| data | your Stage A results (at chart E's ranges) for the 6 corrected Stage A pots; for BTN Raise 2, BB Call 1, its item-11 set solves and its 164 reference solves of 5.26. All 7 pots are on the same 164 reference flops |
| model | the truth is the empirical joint distribution of those 164 flops, so each pot's true gain is its Stage A point gain. The R1 shares weight the pots |
| simulation | 1,000 references of 164 flops drawn with replacement, using mulberry32(5340003). The whole rule G534 is applied to each one |
| pooled gain on the Stage A data | 41.64e-4, lower bound 27.46e-4 |
| lower bound above 0 | in 1,000 of 1,000 |
| no pot below 0 | in 997 of 1,000 (a pot fell below 0 in 3: CO 0.3%, HJ 0.3%, BTN 0.1%) |
| tool | `validation/5.34/power/power534.py` (Python and numpy, apart from the JavaScript). Before use, it matched every Stage A number and every item-11 number to 8.6e-14 (relative) |

**Limits of this number:**

* R1's ranges differ from chart E's, where Stage A measured;
* the fresh reference leaves out 20.4% of the flop weight;
* 164 flops stand in for the truth;
* the percentile bootstrap is approximate.

It is reported and decides nothing.

## Part 2: the one retest of UTG Raise 2, BB Call 1

* **The pot:** UTG Raise 2, BB Call 1, 3.62% of deals at R1. In Stage A it failed F1 by a hair: the lower bound of D2 was
  −0.50e-4.
* **Solves:** set 1 and set 2 of flopset-5.32-v1 and the same 164 fresh reference flops, at this pot's R1 record. That
  is 292 solves, alternating set 1, set 2 and reference, as in Stage A.
* **The rule:** V11 and A11, exactly as in F1. "As in F1" is checked: on the Stage A data, `pf534.pairs` gives
  `pf532a.f1`'s numbers bit for bit.
* **The chance (stated before measuring):** if the pot gains nothing, the chance that it passes this time is at most
  about 2.5%. The chance that it passes at least one of its two attempts is at most about 5% (union bound), against
  2.5% for a single attempt. Both figures are approximate, because the bootstrap is approximate.
* **Consequence (fixed in the plan):**
  * if it passes, the pot is a candidate for correction in a later chart, under a new chart model identifier, and
    pf-5.31-fs-v1 is not changed;
  * if it fails, the pot keeps the 5.18 estimate, with no third attempt.

## How the analysis was checked before any real data exists

* **Two recomputations.** `tools/pf534.js g534` (the shipped tool) and `validation/5.34/check/g534check.py`
  (independent Python and numpy) both read the raw `num` and `den` of every solve. Both apply every check listed under
  "no verdict" above.
* **Three synthetic data sets.** `validation/5.34/check/synth534.js` makes complete zips with the real file layout:
  1,440 chart-check solves and 896 round-2 solves. Their values are made from the kit records with noise; a pot can be
  made to lose ground.

| synthetic case | G534 | pooled gain (lower, upper), 1e-4 | lost ground | retest | JavaScript against Python |
|---|---|---|---|---|---|
| values better than the estimate | PASS | 32.34 (31.53, 33.11) | none | PASS | 1.9e-15 |
| SB Limp, BB Check made bad | FAIL (both conditions) | −2.84 (−3.75, −1.91) | SB Limp, BB Check (−180.1) | PASS | 6.5e-15 |
| UTG Raise 2, SB Call 1.5 made bad, pooled still good | FAIL (condition 2 only) | 32.46 (31.55, 33.28) | UTG Raise 2, SB Call 1.5 (−46.0) | PASS | 3.1e-15 |

* **Missing or wrong inputs give no verdict.** Each of these does: a missing solve, an extra file, a result with other
  cards, a null value.
* The tests are in `tests/v534.test.js`.

## Part 3: the launcher

`Run 5.34 chart check on this PC.bat` runs the 1,440 solves: pots 1 to 7, 164 reference solves each, then pot 8, 292
solves.

* It uses the same flop solver as Stage A, unchanged.
* It runs at most 6 solves at a time, inside the thread limit, and finishes one pot before the next.
* It is resumable.
* It times its first 6 solves and prints an estimate.
* It shares the lock of the other long launchers, and the busy check refuses it while one runs.
* It writes one results zip whenever it stops, with the raw `num` and `den` of every solve.

**Runtime, an ESTIMATE:**

* About 6.4 hours on your PC at 6 solves at a time. This comes from your measured Stage A seconds per solve for the
  same pots (the BTN pot is not in Stage A: its development-machine seconds × 1.099, your PC's measured ratio), times
  the number of solves, divided by 6, times Stage A's wall factor 1.010.
* The development machine's own first 6 solves of each pot, at R1's ranges, × 1.099, give about 11.9 hours. They were
  measured 3 at a time while the regression suite ran on the same 4 cores, so they run slow.
* **Are the solves at R1 larger?** No more than a little. For the first 6 solves of each pot, hands (product of the two
  players) × iterations is within −11% to +25% of that pot's Stage A mean. Scaling your Stage A seconds by it gives 6.7
  hours. So most of the gap between 6.4 and 11.9 hours is the load on this machine.
* **The range stated to you, between about 5 and 12 hours, is a judgement, not a computed interval.** Its low end is
  three quarters of the plan's estimate; its high end is the loaded figure of this machine.
* The ranges and flops differ from Stage A's, so the real time may be shorter or longer.
* **A check after the fact (reported; the launcher keeps the plan's estimate).** Round 2 of 5.33 arrived during 5.34.
  It solved the 7 pots of part 1 on your PC at R1's ranges, on the set flops. Its mean seconds a solve are within −10%
  to +8% of the Stage A seconds used above. The BTN pot, not in Stage A, took 24% less than its development-machine
  figure. With round 2's seconds in place of the plan's, the estimate is again about 6.4 hours. Round 2 itself took 4.3
  hours; its estimate was 4.4.

The quick trial gives the same numbers in three places:

* under Linux Node.js;
* under Wine with the official Windows Node.js 22.23.5 (6 of 6 solves identical number for number to the Linux run, and to the development machine's timing solves of the same flops);
* on the hosted Windows runner (WINDOWS-CI-5.34.md).

## What is not done

* No G534 verdict and no retest verdict: the chart-check zip has not arrived.
* Rule F4 of 5.33 (chart R2 against R1) is not computed. It needs the chart R2 solved, and no chart is built in 5.34.
* No chart is built or changed; pf-5.31-fs-v1 and its library keep their bytes.
* No percentage of GTO is claimed.
