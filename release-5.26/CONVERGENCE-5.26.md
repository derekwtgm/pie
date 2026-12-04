# EightMax 5.26: preflop charts from flop solves (Phase 9), the measurements

Plan: `plan-5.26.json` (in this folder and in `source/tools`). It was committed to the development branch before anything
was measured (commit 0168b43). Amendment 1 (commit 7623bed) came before any three-way comparison. Amendment 2 (commit
5f80daf) came **after** the one-flop pipeline check of item 10, and says so (section 4). Evidence: `validation/5.26/`
(`benchmark/`: every solve, fit, comparison and chart; `three-pipeline/`; `three-memory/`; the flop solves and chart states themselves are in
`EightMax-5.26-evidence-beside.zip`, beside the archive). Tool: `source/tools/pf526.js`.

No percentage of GTO is stated. "Points" are points of the pot: a pot share of 0.01 is one point.

## 1. The method (item 7): fit-5.26-v1

5.19 replaced the estimate of a heads-up pot class by class with the values of 8 to 12 flop solves, and those values
were mostly flop noise. 5.26 fits the estimate's parameters to the solves of a pot instead. The noise of each flop then
averages over all 169 classes. The family is the 5.18 estimate with 12 free numbers per pot:

    share_p(h) = sum_y MT[y,h] r_o(y) ((1+2m) sigmoid(a LG[h,y] +/- c + sum_i g_i (f_i(h) - f_i(y))) - m) / sum_y MT[y,h] r_o(y)

* **a** is the slope on the heads-up equity logit.
* **c** is the shift: +c for the player in position and -c for the one out of position, so the two shares still add
  up to the pot.
* **m** is the leverage.
* **g1 to g9** weight the nine playability features of `web/lib_deep.js`.

The fit is weighted least squares (weight pi(h) times reach, per player, the two players averaged), solved by
Levenberg-Marquardt starting at the 5.18 parameters. A fitted pot enters the chart model pf-5.19-v1, which is
unchanged, through its existing "solved" table: correction = fitted share - estimate at the reference ranges, for every
class, to four decimals.

**Rule P0 (precondition): PASS.** At the 5.18 parameters the family is `lib_deep` `estShare`:

* at the benchmark pot, 338 class values, largest difference 2.2e-16 (`validation/5.26/benchmark/check-P0.json`);
* in the regression suite, at every heads-up pot of a six-max chart (`tests/v526.test.js`).

The fit also recovers 12 known parameters from exact family data to within 2e-4.

**The flops.** 164 different flops were drawn from the 1,755 flop classes, in proportion to their weight, without
replacement (seed 5260001). Draws 1 to 50 are fit set A, 51 to 100 fit set B, and 101 to 164 the held-out set H.
None are stratified neighbours. `source/tools/kit526/flops-check.json` lists them, and the regression suite draws them
again bit for bit.

| set | flops | rainbow / two-tone / monotone | paired |
|---|---|---|---|
| A | 50 | 23 / 26 / 1 | 6 |
| B | 50 | 16 / 33 / 1 | 10 |
| H | 64 | 25 / 39 / 0 | 16 |

## 2. The benchmark (item 8)

**The pot:** six-max, 25 bb, 0.1 bb ante. BTN opens to 2 bb and BB calls. Pot 5.1 bb, stack-to-pot ratio 4.49. It
happens on 5.48% of deals. BB's range is 45.2% (133 classes) and BTN's 39.8% (128 classes).

**The reference chart E:** model pf-5.19-v1 with the 5.18 rules (at most three players in a pot, no cold 4-bets) and
no solved values, which is the 5.18 estimate. It ran 1,000 iterations to 0.00046 bb. Its largest S4 move from the
shipped 5.18 six-max 25 bb chart is 0.69 points (RMS 0.16).

**The flop solves:** 164 heads-up vector-CFR solves (`tools/pf519.js` flopJob, unchanged), 50 to 90 iterations each,
all below 0.5% of the pot (largest 0.4998%). They averaged 105 s each, three at a time.

**The two fits**, in sample on their own 50 flops (weighted mean absolute difference, points):

| fit | estimate | fit | a | c | m |
|---|---|---|---|---|---|
| 5.18 parameters | | | 1.272 | 0.201 | 0.142 |
| A | 6.15 | 4.09 | 0.020 | 0.004 | 36.0 |
| B | 5.22 | 3.62 | 0.013 | 0.003 | 44.2 |

Both fits go to the same corner of the family: a very small slope with a very large leverage. There the sigmoid works
as a straight line in the logit, and a and m can trade off against each other. The plan does not constrain the
parameters, and the method was not changed after this was seen.

### Rule R8_1 (primary): **FAIL**

On the 64 held-out flops, D = MSE(estimate) - MSE(fit). The interval is a percentile bootstrap over the held-out flops
(2,000 resamples, seed 5260002). PASS requires the lower bound to be above 0 for fit A **and** fit B.

| values | MSE x 1e4 | mean absolute difference (points) |
|---|---|---|
| 5.18 estimate | 37.04 | 4.35 |
| fit A | 57.20 | 5.85 |
| fit B | 31.85 | 4.36 |
| 5.19 direct correction from set A (secondary) | 77.23 | 6.78 |
| 5.19 direct correction from set B (secondary) | 38.89 | 4.76 |

| | D x 1e4 | 95% interval |
|---|---|---|
| fit A | -20.16 | [-46.18, 4.83] |
| fit B | 5.19 | [-11.22, 21.10] |

Fit A is worse than the estimate. Fit B is nearer by a small amount that the interval does not separate from zero. The
benchmark therefore **fails**. The 5.19 direct correction from set A is also worse than the estimate; its interval
lies entirely below zero.

### Rule R8_2 (the ranges): the change is NOT larger than the fit-to-fit difference

Charts A and B are the 5.18 rules with the benchmark pot's table from fit A or fit B, each solved from zero regrets:

* chart A: 1,200 iterations, 0.00047 bb;
* chart B: 1,100 iterations, 0.00041 bb.

| S4 (points) | E-A | E-B | A-B | larger than fit-to-fit? |
|---|---|---|---|---|
| largest move (primary) | 1.73 | 6.92 | 5.24 | **no** (min 1.73 < 5.24) |
| RMS | 0.47 | 1.33 | 0.96 | no |

Class by class (pi-weighted mean absolute difference of the frequency, percentage points):

| | E-A | E-B | A-B | larger? |
|---|---|---|---|---|
| BTN first in, raise | 7.25 | 8.60 | 4.67 | yes |
| BTN first in, all-in | 0.00 | 0.00 | 0.00 | (BTN never jams first in) |
| BB facing the BTN open, call | 28.81 | 44.74 | 40.37 | no |
| BB facing the BTN open, raise | 0.04 | 0.00 | 0.04 | no |
| BB facing the BTN open, all-in | 14.83 | 12.24 | 17.60 | no |

The two independent fits move BB's calling and jamming hand by hand more than either moves it away from the 5.18
chart. Many classes sit near indifference between calling and jamming, so their split swings with small value
changes. Only BTN's open-raise classes move further from 5.18 than the two fits differ from each other.

### Exploratory, not part of any rule

Labelled as such in `validation/5.26/benchmark/exploratory.json`:

* **A fit on all 100 fit flops (A+B):** MSE 37.91 x 1e-4 on H (mean absolute 4.86). No better than the estimate
  (37.04).
* **The held-out set split in two (32 against 32 flops):** the halves differ by MSE 49.32 x 1e-4 (mean absolute
  5.71 points).
* **The raw solved shares of A against B (50 against 50 flops):** MSE 63.10 x 1e-4 (6.21 points).

Two independent sets of 32 random flops disagree with each other more than the estimate disagrees with 64. Even at 50
to 64 random flops a pot, the per-class values of this pot still carry flop noise comparable to the error being
corrected. Fitting 12 numbers instead of 338 did not remove it at this flop count. That is what fit A against fit B
shows.

## 3. The extension (item 9): not run

By the plan, item 9 runs only if the benchmark passes. It did not, so no further pot was fitted and no chart changed.
**The 5.18 charts stay first**: `lib_deeplib.js`, `lib_deeplib6.js`, `lib_deeplib519.js` and `lib_deeplib520.js` keep
their bytes, and the regression suite and the Windows section "5.26" check that. The PC launcher contains no extension
step.

## 4. The three-way check (item 10): the verdict waits for your PC

**The pot:** six-max 25 bb. HJ opens to 2, SB calls, BB calls (the most frequent three-way pot of chart E). Pot 6.6 bb;
each player has 22.9 bb behind. Postflop order is SB, BB, HJ; ranges are 112, 442 and 324 combos on Ks9h8s.

**The estimate:** `estShare3`, a new read-only function of `web/lib_deep.js`. It gives the three-way rule of
`showVals`: pairwise shares combined into the chance of winning the main pot. It equals the value the engine trains
with at every three-way pot of the chart: 30 pots, largest difference 1.6e-15, and also in the regression suite.

**The solve:** the native multiway engine (external sampling). Flop 33%, turn 75%, river 75%, raises all-in, at most
two bets a street. Measured: the per-hand value of SB, the first seat to act, by sampled action EVs at the flop root
(4,000 samples a hand, about 0.15% of the pot standard error a hand). The engine gives per-hand values only for the
seat that acts at the queried node, so HJ's and BB's per-class values are not measured.

**Amendment 1 (before any comparison): the Ranked grouping.** With exact cards the solve held 51.6 million rows and
4.9 GB after 10 million updates, still growing linearly, so it cannot fit 16 GB at convergence. Ranked held 3.4
million rows and 340 MB (`validation/5.26/three-memory/`). An engine state takes at most 10 million updates. The solve
therefore uses 32 deals per update.

**The pipeline check on this machine** (one flop, Js8h3h, 20 million deals):

* half against full budget: 0.61 points (below the 1-point convergence rule);
* estimate against solve: 26.4 points;
* mean SB share: solved 20.4%, estimate 30.9%.

**This is not a verdict.** One flop's per-class values are flop-specific. Ah2h holds 0.68 of the pot with the nut
flush draw, while A7o holds 0.006. The estimate is an average over all flops.

**Amendment 2, written after seeing that check (disclosed in the plan).** The check showed that a 6-flop result would
mostly measure flop noise. Compared with the heads-up estimate's error on 64 flops, the comparison would be decided by
the number of flops. Item 10 therefore now uses 24 flops (the first 24 of set H). The reference is the 5.18 heads-up
estimate's error on the **same number** of held-out flops (`estimateMaeFirstH` in the benchmark comparison).

* **CONSISTENT** if the three-way error is at most that reference.
* **WORSE THAN HEADS-UP** otherwise.
* **No verdict** if the solve does not converge (half against full budget 1 point or more).

**On your PC:** `Run 5.26 preflop fit on this PC.bat`. It runs 24 flops, three at a time (never more than six), with
100 million deals each. Expect about 2 to 4 hours; this is estimated from the development machine's 44,000 deals a
second on four busy threads, and has not been measured on your PC. It is resumable. Send back
`EightMax-5.26-pc-results.zip`. **The item 10 verdict waits for that run.**
