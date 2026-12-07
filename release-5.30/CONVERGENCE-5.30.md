# EightMax 5.30: measurements and decisions

All rules are in `plan-5.30.json`. It was committed to the development branch (commit `c3057c3`) before any equity
was computed and before any flop was solved. It has no amendment. Proven, tested and untested are kept apart at the
end. No percentage of GTO is stated.

## Summary

| Item | Rule (written before) | Result |
|---|---|---|
| 10: precondition | P10: the exact all-flop equity equals the preflop tables (tolerance 2e-5) | **PASS** (largest difference 1.97e-6) |
| 10: set size | S10: the smallest K at which both sets have E ≤ 0.25 and M ≤ 1.0 point | **NOT MET** at any size. K* = 64 by the rule. The best size was 32, at E 0.72 |
| 11: precondition | P11: three 5.26 reference flops, solved again, give the stored numbers | **PASS** (identical, 3 × 676 numbers) |
| 11: values | V11: both sets nearer the 164-flop reference than the 5.18 estimate (bootstrap lower bounds > 0) | **PASS** |
| 11: agreement | A11: the two sets agree with each other more closely than either agrees with the estimate | **PASS** |
| 11 | PASS if and only if V11 and A11 both pass | **PASS** |
| 12 | Only if item 11 passes: a written proposal, nothing built | **Written:** `EXTENSION-PROPOSAL-5.30.md` |

In plain terms:
* **The criterion of item 10 failed.** No set reproduced the exact all-flop equities to the precision that was asked.
* **Item 11 passed** on the one benchmark pot, by the rules written before.
* **The sets share their error.** A diagnostic written after the result shows that the two sets make largely the same
  error. So rule A11, two sets built by one rule agreeing, is weaker evidence than it looks. Rule V11 carries the
  result.
* **No chart, chart model or library changes in 5.30.**

## Item 10: the fixed weighted flop set (flopset-5.30-v1), checked on exact quantities

### The method, as written before measuring

* **Population.** The 1,755 flop classes, each with its raw weight (22,100 raw flops in all).
* **Candidates.** The 1,591 classes outside the 164 random flops of 5.26, which stay the reference of item 11.
* **Pools.** The candidates are split by random keys (seed 5300001) into pool 1 (796 classes) and pool 2 (795).
* **Embedding of a flop.** For each of the 169 hand classes:
  * the share of its combos that miss the flop;
  * their exact equity against a uniform random hand, over every turn and river.

  Both are scaled by sqrt(pi). That gives 338 numbers a flop.
* **A set of K flops.** The weighted k-medoids over all 1,755 flops, with medoids taken from one pool:
  * a greedy build, then best-swap sweeps until no swap gains 1e-12 of the objective;
  * each set flop's weight is the raw weight of the flops nearest to it.
* **Size rule S10.** K* is the smallest K in {16, 24, 32, 48, 64} at which BOTH sets have:
  * E ≤ 0.25 points, where E is the pi·reach-weighted mean absolute error of range-against-range equity by class, the
    two players averaged;
  * M ≤ 1.0 point, where M is the largest error of any candidate class.

  The quantity is computed at the benchmark pot (six-max 25 bb, BTN opens to 2 bb, BB calls; ranges of chart E). If no
  K qualifies, K* = 64, and item 11 still runs.

### The exact quantity

`tools/pf530.js equity` computes, for every flop class, the exact range-against-range equity by class. It covers every
turn and river, every opponent combo, and card removal. It uses the weighting of `tools/pf519.js` flopJob, with equity
in place of the solved value.

* It ran in 210 s, 2 processes at a time, for three ranges: a uniform random hand, BB's range and BTN's range.
* It agrees with a brute-force enumeration to 2.2e-16. This is in the regression suite.

**Rule P10 (precondition): PASS.** Averaged over all 1,755 classes with their raw weights, the exact flop equities equal
the preflop all-in equity tables of `web/lib_eqdata.js`:
* 261 class values, largest difference 1.97e-6;
* against a random hand, largest difference 1.30e-6;
* the tolerance was 2e-5, and the tables are stored to 1/65535.

So the all-flop value against which each set is measured is the true preflop value.

### Rule S10: **NOT MET at any size. K* = 64 by the rule**

| K | set 1: E | set 1: M | set 2: E | set 2: M | both E ≤ 0.25 and M ≤ 1.0? |
|---|---|---|---|---|---|
| 16 | 0.978 | 3.77 (BTN TT) | 0.989 | 4.03 (BB K2s) | no |
| 24 | 1.030 | 4.07 (BB QTs) | 0.737 | 3.31 (BTN 99) | no |
| 32 | 0.722 | 2.47 (BB QTs) | 0.741 | 2.35 (BB 55) | no |
| 48 | 1.267 | 4.30 (BB A5o) | 1.301 | 3.85 (BB A4o) | no |
| 64 | 1.263 | 3.94 (BB A5o) | 1.350 | 4.10 (BB A4o) | no |

E and M are in points of equity. **The criterion of item 10 was not met.** The best size was 32, with E about 0.72,
roughly three times the threshold. The error does not fall as the set grows: it is larger at 48 and 64 than at 32. By
the rule, the two sets of size 64 are THE fixed set (set 1) and its independent twin (set 2). They are shipped as
`source/tools/kit530/flopset.json`.

### Reported, not deciding

| comparison (E / M, points) | K = 16 | 24 | 32 | 48 | 64 |
|---|---|---|---|---|---|
| fixed set 1 | 0.98 / 3.8 | 1.03 / 4.1 | 0.72 / 2.5 | 1.27 / 4.3 | 1.26 / 3.9 |
| fixed set 2 | 0.99 / 4.0 | 0.74 / 3.3 | 0.74 / 2.3 | 1.30 / 3.8 | 1.35 / 4.1 |
| 1,000 random sets (5.26 draw rule), median E [5th, 95th percentile] | 3.03 [2.04, 4.45] | 2.45 [1.67, 3.62] | 2.13 [1.45, 3.13] | 1.74 [1.13, 2.51] | 1.48 [1.00, 2.16] |
| random sets at least as good as set 1 / set 2 | 0 / 0 | 0 / 0 | 0 / 0 | 10.4% / 12.5% | 24.6% / 34.9% |
| the 5.19 stratified subset (EM.flopSubset) | 3.04 / 12.5 | 2.69 / 13.6 | 2.23 / 12.2 | 1.58 / 6.1 | **0.88 / 4.5** |
| second moment (per-combo equity squared), set 1 / set 2 | 1.35 / 1.43 | 1.21 / 1.03 | 0.97 / 1.16 | 1.61 / 1.61 | 1.54 / 1.58 |
| equity against a random hand (in sample), set 1 / set 2 | 0.90 / 0.98 | 0.77 / 0.68 | 0.77 / 0.63 | 1.16 / 1.11 | 1.21 / 1.14 |

The 5.26 sets, each flop weight 1:
* A (50 flops): E 2.01, M 6.06;
* B (50 flops): E 1.95, M 7.28;
* H (64 flops): E 1.64, M 5.52;
* all 164 (the reference of item 11): E 0.76, M 2.81.

How to read the comparisons:
* At 16 to 32 flops the fixed sets are much better than random sets of the same size: no random set out of 1,000 was as
  good.
* At 64 flops, 25% to 35% of random sets do as well, and the stratified rule of 5.19 does better (0.88).
* The quantity the sets were built from (equity against a random hand) also gets worse beyond 32 flops (1.21 at 64,
  against 0.77 at 32). So the failure lies in the method, not in the choice of quantity to check.

### Why, as far as the exact numbers show (written after the S10 result was seen; it decides nothing)

Share of the raw weight, all flops against the fixed sets (`validation/5.30/item10/composition.json`):

| texture | all flops | K = 16 (set 1 / 2) | K = 32 | K = 64 |
|---|---|---|---|---|
| paired (and trips) | 17.1% | 0% / 0% | 0% / 0% | **0% / 0%** |
| monotone | 5.2% | 48.8% / 49.2% | 8.5% / 22.2% | 0% / 0% |
| rainbow | 39.8% | 0% / 0% | 2.3% / 7.7% | 32.2% / 34.8% |
| A-high | 21.7% | 26.1% / 24.4% | 29.0% / 30.4% | 35.3% / 34.5% |

* **No fixed set of any size holds a paired flop.**
  * In the embedding, a paired flop differs from its unpaired neighbours mainly in the pocket-pair classes, and these
    carry little weight (6 of 1,326 combos each).
  * So a medoid placed among the far more numerous unpaired flops "covers" the paired flops at a small distance.
  * The paired flops' weight then goes to unpaired flops.
* **The mix of the rest moves with K.** At 16 flops, half the weight is on monotone flops. At 64 flops, A-high flops
  carry 35% of the weight against 22%.
* **The result is a bias in the class values.** At 64 flops the worst classes are A5o and A4o: offsuit aces gain too
  much from boards with an ace.
* A medoid minimises the sum of distances. It does not keep the weighted mean of the embedding. Over 64 clusters these
  biases do not cancel: the mean error at 64 is larger than at 32.

This is a property of the method that was written down. It is not a bug:
* the k-medoids reaches a local optimum where no single swap helps (regression suite);
* re-running it from the stored equities rebuilds the shipped sets bit for bit;
* the objective falls with K as it must (3,502, 3,324, 3,206, 3,029 and 2,865 for set 1).

The method was **not** changed after this was seen.

### Generality (reported, not deciding)

The same exact check, for the two sets of 64 flops, on the 8 heads-up pots with the largest share of deals in chart E
(six-max 25 bb). Ranges are their reach in chart E, and candidate classes follow the 5.19 rule
(`validation/5.30/item10/generality/general.json`). The random sets are 200 draws of 64 flops by the 5.26 rule.

| Pot | Share of deals | Set 1: E / M (worst class) | Set 2: E / M (worst class) | Random sets of 64: median E [5th, 95th] |
|---|---|---|---|---|
| SB Limp, BB Check | 9.9% | 0.93 / 3.9 (SB A5o) | 0.84 / 3.8 (BB A4o) | 1.51 [1.14, 2.09] |
| BTN Raise 2, BB Call 1 (item 11) | 5.5% | 1.26 / 3.9 (BB A5o) | 1.35 / 4.1 (BB A4o) | 1.53 [1.04, 2.11] |
| CO Raise 2, BB Call 1 | 4.9% | 1.44 / 4.0 (BB A5o) | 1.50 / 4.2 (BB A4o) | 1.51 [1.02, 2.19] |
| HJ Raise 2, BB Call 1 | 4.6% | 1.49 / 4.1 (BB A5o) | 1.52 / 4.4 (BB A4o) | 1.52 [1.03, 2.20] |
| UTG Raise 2, BB Call 1 | 3.9% | 1.56 / 4.2 (BB A5o) | 1.54 / 4.3 (BB A4o) | 1.48 [1.01, 2.14] |
| SB Limp, BB Raise 3, SB Call 2 | 1.8% | 1.20 / 4.0 (SB A5o) | 1.26 / 4.0 (SB A4o) | 1.57 [1.06, 2.22] |
| SB Raise 3, BB Call 2 | 1.0% | 1.20 / 4.1 (BB J2s) | 1.31 / 3.9 (SB A4o) | 1.51 [1.02, 2.19] |
| UTG Raise 2, SB Call 1.5 | 0.7% | **2.28 / 7.1 (UTG JJ)** | **2.02 / 5.9 (UTG QQ)** | 1.51 [1.00, 2.36] |

How to read it:
* On the two limped pots and the two SB pots, the sets are better than the median random set of 64 flops.
* On the raised pots against the BB, the sets are about as good as the median random set.
* On UTG against the SB, both sets are clearly worse than the median random set, near its 95th percentile. The worst
  classes there are UTG's overpairs.
* The worst class is an offsuit ace (A5o or A4o) on 6 of the 8 pots for set 1 and 7 of the 8 for set 2. The bias of
  the sets follows them from pot to pot.

## Item 11: the six-max 25 bb benchmark on the fixed set (set-5.30-v1)

### What was run, as written before

* **The pot:** six-max, 25 bb, 0.1 bb ante; BTN opens to 2 bb, BB calls (key `3:Raise 2|5:Call 1`). Ranges, candidate
  classes and the 5.18 estimate e are those of 5.26 (`validation/5.26/benchmark/refs.json`, SHA-256 checked by the
  regression suite).
* **The solves:** `tools/pf519.js` flopJob, unchanged: heads-up vector CFR over exact hands; bets of 33% of the pot on
  the flop and 75% on the turn and river; raises all-in; until 0.5% of the pot or 150 iterations. One solve on each of
  the 64 flops of set 1 and the 64 flops of set 2.
* **The two independent runs:** set 1 and set 2. They are built by the same rule from disjoint halves of the candidate
  flops and solved separately. Solving one set twice would agree trivially, because vector CFR is deterministic.
* **The reference uR:** the 164 random flop solves of 5.26 (sets A, B and H), each flop weight 1. Its flops are outside
  both pools, and no set was chosen with any solve.
* **The values:**
  * u1 and u2: per player and hand class, num and den summed over the set's flops with weight v_f each, share =
    0.5 + num / den / pot;
  * e: the 5.18 estimate.
* **The errors:** werr of 5.26, weight π(h) · reach_p(h) over the candidate classes, the two players averaged. MSE is in
  points squared; a point is 1% of the pot.

The run: `node source/tools/pf530.js solve` and then `bench`, on the development machine, 3 solves at a time, 87
minutes in all, with other work running beside it. Logs:
`validation/5.30/item11/solve.log` and `bench.log`. All 131 results: `validation/5.30/item11/flop-results.tar.gz`.

### P11 (precondition): PASS

Three reference flops were solved again with the 5.30 code: draw 1 of set A (JhJsTd), draw 51 of set B (7h7s4s) and
draw 101 of set H (Js8h3h). Each gave the stored num and den of 5.26, all 676 numbers identical, at the same iteration
count. So the 164 stored reference solves are what the 5.30 code gives, and they were not solved again.

### V11 (are the set's values nearer the reference than the estimate?): PASS

| Values | MSE against the reference uR (points²) |
|---|---|
| 5.18 estimate e | 28.45 |
| **set 1, u1** | **13.73** |
| **set 2, u2** | **12.56** |

D_i = MSE(e, uR) − MSE(u_i, uR), with a 95% percentile bootstrap over the 164 reference flops (2,000 resamples, the
same resamples for both sets, seed 5300002):

| | D (points²) | 95% interval | lower bound > 0? |
|---|---|---|---|
| set 1 | 14.72 | [3.26, 24.79] | yes |
| set 2 | 15.89 | [2.46, 27.42] | yes |

### A11 (do the two runs agree with each other more closely than either agrees with the estimate?): PASS

| Pair | MSE (points²) |
|---|---|
| **u1 against u2** | **3.30** |
| u1 against e | 35.09 |
| u2 against e | 37.99 |

### Verdict: **item 11 PASSES**

V11 and A11 both pass. By the plan, item 12 is written (below).

### Reported, not deciding (listed in the plan)

Mean absolute differences in points (both players averaged, then BB / BTN):

| Pair | Both | BB (out of position) | BTN (in position) |
|---|---|---|---|
| u1 – u2 | 1.27 | 1.50 | 1.05 |
| u1 – uR | 2.93 | 3.17 | 2.70 |
| u2 – uR | 2.81 | 2.84 | 2.78 |
| e – uR | 3.61 | 3.39 | 3.83 |
| u1 – e | 4.05 | 4.07 | 4.03 |
| u2 – e | 4.27 | 4.31 | 4.23 |

* **The reference split in two:** the odd and even draws, 82 flops each. The halves are 4.32 points apart (MSE 29.91).
  So a random set of 82 flops differs from another by more than either fixed set differs from all 164.
* **fit-5.26-v1 refitted on each set, with flop weights:**
  * D = 10.40 [0.34, 19.26] on set 1 and 10.82 [0.11, 20.38] on set 2;
  * the mean absolute difference to the reference is 3.47 and 3.48 points;
  * the fit stopped at its 200-iteration cap on both sets.

  The fitted shape is worse than the set's own values: it gives up part of the gain.
* **The solves:**

| Solves | Count | Iterations | Largest exploitability (% of pot) | Mean seconds (3 at a time, 4 processors) |
|---|---|---|---|---|
| set 1 | 64 | 60 to 70 | 0.500 | 131 |
| set 2 | 64 | 60 to 80 | 0.497 | 109 |
| P11 | 3 | 60 to 70 | 0.476 | 86 |
| reference (5.26) | 164 | 50 to 90 | 0.500 | 105 |

### After the result: how much of the error the two sets share (written after item 11 was seen; it decides nothing)

Computed by `node source/tools/pf530.js bias` (`validation/5.30/item11/bias.json`, checked by the regression suite).

**1. The two sets make largely the same error.**

On exact equity, at the benchmark pot:

| Comparison | E (points) |
|---|---|
| set 1 against all flops | 1.26 |
| set 2 against all flops | 1.35 |
| the 164 reference flops against all flops | 0.76 |
| **set 1 against set 2** | **0.47** |

* The weighted correlation of the two sets' signed errors is **0.92**.
* On the solved values, the correlation of u1 − uR with u2 − uR is 0.87.
* The two sets are near each other because they share the bias of item 10: no paired flop, and too much weight on
  ace-high flops.
* So **A11 passing does not show that the values are near the all-flop value.** Two sets built by one rule agree
  partly because they make the same mistakes. The evidence that they are nearer than the estimate is V11, against
  random flops that no rule chose.

**2. A rough split of the error.** It rests on two assumptions:
* the reference's own error is independent of the sets' errors;
* the reference's own error is a quarter of the squared difference of its two halves.

Neither assumption is proven. On them, the MSE against the all-flop value (points²) is:

| Values | MSE (points²) |
|---|---|
| reference uR (164 random flops) | 7.5 |
| set 1 | 6.3 |
| set 2 | 5.1 |
| 5.18 estimate | 21.0 |

* The two sets share about 4.0 points² of their error, and the correlation of their own errors is about 0.71.
* So the twin difference (3.30) understates each set's own error, about 5 to 6, by about half.

**3. A fixed set against a random set of the same size.** Each 5.26 random set (A and B of 50 flops, H of 64) and the
two fixed sets were compared with the reference flops that are not in that random set:

| Against | Random set | Set 1 | Set 2 | Estimate |
|---|---|---|---|---|
| the 114 flops of B and H | A (50 flops): 61.3 | 22.5 | 21.3 | 32.6 |
| the 114 flops of A and H | B (50 flops): 30.4 | 16.0 | 16.5 | 28.7 |
| the 100 flops of A and B | H (64 flops): 42.0 | 17.2 | 14.2 | 39.3 |

The values are MSE in points².
* The fixed sets of 64 flops are 2 to 3 times nearer held-out random flops than random sets of 50 to 64 flops.
* The random sets are about as far off as the estimate.
* This is the flop noise that defeated the fits of 5.19, 5.26 and 5.27. A fixed set removes most of it. It does not
  remove the shared bias.
* On exact equity the picture is the same:
  * the fixed sets (1.26, 1.35) beat the 5.26 random sets (A 2.01, B 1.95, H 1.64);
  * they do not beat all 164 random flops together (0.76).

## Item 12: the extension to other pots (proposal only)

Item 11 passed, so `EXTENSION-PROPOSAL-5.30.md` is written. It proposes:
* which pots;
* the set to reuse;
* the solving budget and the runtime on your PC;
* how the values would enter a chart under new identifiers;
* the rules a new chart would have to pass before it is shown first.

**Nothing of it is built in 5.30.** No chart, chart model, library or correction table is made. The 5.18 charts stay
first. The regression suite and the Windows section "5.30" check this.

## Proven, tested, untested

**Proven** (exact arithmetic, or a property of the code that the regression suite checks exactly):
* The exact flop equity equals a brute-force enumeration of every runout and opponent combo, to 2.2e-16.
* P10: averaged over all 1,755 flop classes, the exact equities are the preflop tables (largest difference 1.97e-6).
* The k-medoids stops where no single swap helps. Run again from the stored equities, it gives the shipped sets bit for
  bit.
* S10 is not met at any size. E and M are exact numbers, with no sampling in them.
* P11: three reference solves were repeated, number for number.
* The 5.30 aggregation with weight 1 is the aggregation of 5.26.
* Item 11's numbers can be recomputed from the stored solves (regression suite).

**Tested** (measured on the development machine; carries sampling error):
* V11 and A11 on the one benchmark pot (bootstrap intervals above).
* The generality table (exact equity, 8 pots; random sets by sampling).
* The diagnostics after item 11 (the rough split rests on unproven assumptions).

**Untested:**
* Any other pot with solves. The generality check is on exact equity only, and on UTG against the SB the sets are
  worse than a typical random set.
* Eight-max, other stack depths and three-way pots.
* Whether the set's values are near the all-flop value of this pot beyond what the 164-flop reference shows. The
  reference has its own error, estimated at about 7.5 points².
* Values in a chart: none was made.
* Anything on your PC: 5.30 needs no long run there (WINDOWS-TESTS-5.30.md). The 5.29 three-way kit is still open.
* The flop solves are those of a fixed bet abstraction (one size per street, all-in raises) stopped at 0.5% of the pot.
  The values are those of that abstraction.
