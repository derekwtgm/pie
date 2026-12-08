# EightMax 5.31: measurements and decisions

All rules are in `plan-5.31.json`. It was committed to the development branch (commit `429ea28`, 21:45 UTC) before any
equity was read or computed and before any flop was solved (the first spot check ran at 21:47, the first solve at
21:48). It has no amendment. Proven, tested and untested are kept apart at the end. No percentage of GTO is stated.

5.31 is Stage 0 of `EXTENSION-PROPOSAL-5.30.md` and nothing else: a stratified flop set, measured under the rules of 5.30.
Stage A is not started. No chart, chart model, chart library or correction table is made.

## Summary

| Item | Rule (written before) | Result |
|---|---|---|
| inputs | the stored exact equities of 5.30 are used only if 20 flop classes (seed 5310001) recompute bit for bit | **PASS** for both files (33,800 and 175,760 numbers, 0 different) |
| 1: the set | flopset-5.31-v1: the 5.30 k-medoids inside four texture strata, each stratum keeping its share of the weight | **built**: two disjoint sets of 64 flops (11 paired, 3 monotone, 30 two-tone, 20 rainbow), none of the 164 reference flops |
| 2: precondition | P10 (5.30, unchanged): the exact all-flop equity equals the preflop tables | **PASS** (1.97e-6) |
| 2: set size | S10 (5.30, unchanged): the smallest K at which both sets have E ≤ 0.25 and M ≤ 1.0 point | **NOT MET** at any size. K* = 64 by the rule. At 64: E 1.114 and 1.080 |
| 3: generality | 8 pots, exact equity | reported, not deciding (below) |
| 4: P11 | three 5.26 reference flops solved again give the stored numbers | **PASS** (identical, 3 × 676 numbers) |
| 4: V11 | both sets nearer the 164-flop reference than the 5.18 estimate (bootstrap lower bounds > 0) | **PASS**: MSE 9.70 and 9.92 against 28.45 points²; D 18.75 [9.08, 27.50] and 18.53 [9.57, 26.84] |
| 4: A11 | the two sets agree with each other more closely than either agrees with the estimate | **PASS**: 4.00 against 32.38 and 27.57 |
| 4 | PASS if and only if V11 and A11 both pass | **PASS** |
| 5: decision D531 | flopset-5.31-v1 replaces flopset-5.30-v1 if item 4 passes AND its exact E is below 1.263 (set 1) and 1.350 (set 2) | **flopset-5.31-v1 replaces flopset-5.30-v1** for later work: (a) item 4 passed and (b) 1.114 < 1.263 and 1.080 < 1.350 |
| 6: the proposal | its solve counts and runtime change only if K* ≠ 64 or the retained set's mean solve time is outside 86 to 131 s | **unchanged**: K* = 64, and the retained set solved in 90.7 s on average (90.4 and 91.0 by set). No new proposal file |

In plain terms:
* **The stratified set does what Stage 0 asked of it on the benchmark pot.** It holds paired and monotone flops in
  their true shares, and its exact error is lower than that of flopset-5.30-v1, set by set.
* **By the rule written first, it replaces flopset-5.30-v1 for later work.** Nothing in 5.31 uses either set for a
  chart.
* **Two faults remain.** The criterion of item 10 is still not met at any size. Ace-high flops still carry about a third
  of the weight, against 21.7% of all flops. Weak offsuit aces still come out worst.
* **The two sets still share much of their error on exact equity** (correlation 0.83, against 0.92 in 5.30). On the
  solved values the shared part is smaller than in 5.30 by the rough split, but that split rests on unproven
  assumptions.
* **The worst pot of 5.30 is still the worst:** on UTG against the SB the sets are worse than a typical random set.
* **No chart, chart model or library changes in 5.31.** The 5.18 charts stay first.

## Inputs: the stored exact equities of 5.30, spot-checked

Item 2 and item 3 read the exact flop equities that 5.30 computed; they do not depend on any flop set. The plan allowed
this only if 20 flop classes, drawn by mulberry32 seeded 5310001, computed again with `tools/pf530.js flopEquity`
(unchanged), reproduce every stored number bit for bit.

| File | SHA-256 | Ranges | Numbers compared | Different |
|---|---|---|---|---|
| benchmark pot (`validation/5.30/item10/equity.bin`) | `db9a8ee7…` | 3 | 33,800 | **0** |
| 8 generality pots (118 MB, kept on the development machine as in 5.30) | `dd815bcd…` | 17 | 175,760 | **0** |

Both pass (`validation/5.31/item10/spotcheck-benchmark.json`, `spotcheck-generality.json`). So both files were used as
stored. The regression suite repeats the benchmark spot check.

## Item 1: the stratified flop set flopset-5.31-v1

### The method, as written before measuring

Everything of flopset-5.30-v1 is kept, except that the k-medoids runs inside four texture strata:
* the same population (1,755 flop classes, raw weights adding up to 22,100);
* the same embedding (each flop's exact equity profile against a random hand), the same Euclidean distance;
* the same greedy build, swap sweeps, tie rules and stopping rule;
* the same two pools (seed 5300001, the 164 reference flops of 5.26 excluded), so set 1 and set 2 are disjoint;
* the same sizes K of 16, 24, 32, 48 and 64.

| Stratum | Rule (texture tags) | Classes | Raw weight | Share | Pool 1 / pool 2 candidates |
|---|---|---|---|---|---|
| paired | paired or trips | 325 | 3,796 | 17.2% | 151 / 142 |
| monotone | unpaired, one suit | 286 | 1,144 | 5.2% | 142 / 142 |
| two-tone | unpaired, two suits | 858 | 10,296 | 46.6% | 390 / 387 |
| rainbow | unpaired, three suits | 286 | 6,864 | 31.1% | 113 / 124 |

The flops of a stratum go to the stratum's set flops only, so every set gives every stratum exactly its raw weight.
K is split by largest remainder (Hamilton):

| K | paired | monotone | two-tone | rainbow |
|---|---|---|---|---|
| 16 | 3 | 1 | 7 | 5 |
| 24 | 4 | 1 | 11 | 8 |
| 32 | 5 | 2 | 15 | 10 |
| 48 | 8 | 3 | 22 | 15 |
| 64 | 11 | 3 | 30 | 20 |

### The checks of item 1 (all in the regression suite, `tests/v531.test.js`)

* The strata partition the 1,755 classes, and agree with the cards (ranks and suits) of every class.
* The allocation is the one in the plan, and largest-remainder for every K from 4 to 128.
* Every shipped set holds K_s flops of stratum s from its own pool, none of the 164 reference flops; the two sets
  are disjoint.
* The weights are whole numbers adding up to 22,100, and every stratum's weights add up to its raw weight exactly.
* On the real embedding, within every stratum of both sets of size 64, no single swap of a set flop for a candidate
  of the pool lowers the stratum objective.
* Run with all 1,755 classes as one stratum, the stratified code gives flopset-5.30-v1 of every size bit for bit
  (10 sets).
* The shipped file (`source/tools/kit531/flopset.json`, SHA-256 `56ff94ec…`) is rebuilt bit for bit from the stored
  equities, and so is the item 2 report.

The whole build takes about 6 seconds (the strata are small).

## Item 2: item 10 again on the new set (P10, S10 of 5.30, unchanged)

### P10: PASS

The exact all-flop average of range-against-range equity by class at the benchmark pot equals the preflop equity
tables: largest difference 1.97e-6 over 261 class values (tolerance 2e-5); 1.30e-6 against a random hand. The same
as in 5.30, as it must be: the equities are the same.

### S10: **NOT MET at any size. K* = 64 by the rule**

E is the π·reach-weighted mean absolute error of the set's equity by class against the exact all-flop equity, M the
largest error of any class, both in points (1 point = 1% of the pot), both players at the benchmark pot.

| K | 5.31 E, set 1 / set 2 | 5.30 E | 5.31 M | 5.30 M | qualifies (E ≤ 0.25 and M ≤ 1.0)? |
|---|---|---|---|---|---|
| 16 | 2.052 / 2.002 | 0.978 / 0.989 | 6.21 / 6.58 | 3.77 / 4.03 | no |
| 24 | 1.217 / 1.145 | 1.030 / 0.737 | 5.04 / 3.65 | 4.07 / 3.31 | no |
| 32 | 1.005 / 1.244 | 0.722 / 0.741 | 3.74 / 4.09 | 2.47 / 2.35 | no |
| 48 | 0.834 / 1.135 | 1.267 / 1.301 | 2.55 / 3.07 | 4.30 / 3.85 | no |
| **64** | **1.114 / 1.080** | **1.263 / 1.350** | **3.16 / 3.20** | **3.94 / 4.10** | no |

No size met the criterion, so K* = 64, as in 5.30.
* At 48 and 64 flops the stratified sets are better than those of 5.30 on both E and M, set by set.
* At 16 to 32 flops they are worse. With 1 to 2 flops for the monotone stratum and 3 to 5 for the paired one, each of
  those few flops must stand for a whole stratum.
* Neither rule improves steadily with K.

### What the user asked to see beside 5.30

**Paired flops, ace-high weight and the correlation of the two sets' errors:**

| K | paired flops, 5.31 | paired flops, 5.30 | A-high weight, 5.31 | A-high weight, 5.30 | correlation, 5.31 | correlation, 5.30 |
|---|---|---|---|---|---|---|
| 16 | 3 / 3 | 0 / 0 | 38.9% / 39.5% | 26.1% / 24.4% | 0.711 | 0.398 |
| 24 | 4 / 4 | 0 / 0 | 29.8% / 29.1% | 21.0% / 26.2% | 0.554 | 0.476 |
| 32 | 5 / 5 | 0 / 0 | 25.1% / 29.4% | 29.0% / 30.4% | 0.292 | 0.622 |
| 48 | 8 / 8 | 0 / 0 | 27.6% / 31.7% | 34.8% / 35.0% | 0.665 | 0.787 |
| **64** | **11 / 11** | **0 / 0** | **32.8% / 33.9%** | **35.3% / 34.5%** | **0.827** | **0.919** |

* Paired flops are 17.2% of the weight of every 5.31 set, by construction (all flops: 16.9% paired and 0.2% trips).
* A-high flops are 21.7% of all flops. The stratified sets still put about a third of their weight on them. The strata
  are textures, not high cards, so this fault is reduced (35.3% / 34.5% to 32.8% / 33.9% at 64) but not removed.
* The correlation is that of 5.30: the π·reach-weighted correlation of the two sets' signed errors against the exact
  all-flop equity, over the candidate classes of both players. At 64 it falls from 0.92 to 0.83. The two sets still
  share most of their error.

**Texture composition at 64 flops** (share of the 22,100 raw flops):

| | all flops | 5.31 set 1 / set 2 | 5.30 set 1 / set 2 |
|---|---|---|---|
| paired | 16.9% | 17.2% / 17.2% | 0.0% / 0.0% |
| trips | 0.2% | 0.0% / 0.0% | 0.0% / 0.0% |
| monotone | 5.2% | 5.2% / 5.2% | 0.0% / 0.0% |
| two-tone (paired included) | 55.1% | 62.3% / 59.3% | 67.8% / 65.2% |
| rainbow (paired included) | 39.8% | 32.5% / 35.6% | 32.2% / 34.8% |
| A-high | 21.7% | 32.8% / 33.9% | 35.3% / 34.5% |
| K-high | 18.3% | 14.5% / 21.2% | 15.5% / 14.0% |
| 9-high or lower | 22.4% | 21.4% / 13.7% | 15.7% / 15.9% |

flopset-5.30-v1 held no monotone flop either. Trips classes (0.2% of flops) sit in the paired stratum and none was
chosen.

**The five worst classes at 64 flops** (signed error in points; + means the set's equity is too high):

| | 5.31 | 5.30 |
|---|---|---|
| set 1 | BB A3o +3.16, BB A6o +2.99, BTN A3o +2.90, BB A3s +2.84, BTN A6o +2.79 | BB A5o +3.94, BB A5s +3.58, BTN A5o +3.43, BB J2s −3.40, BTN A5s +3.13 |
| set 2 | BTN AKo +3.20, BTN AKs +2.77, BB A7o +2.71, BB A4o +2.62, BB 82s −2.58 | BB A4o +4.10, BTN A4o +3.75, BB A4s +3.67, BTN A4s +3.36, BTN A5o +3.28 |

Weak aces still come out worst, overvalued, now by less. The five worst classes at every size are in
`validation/5.31/item10/item10.json` (`bySize[].sets[].worst5` for 5.31, `beside530[].sets[].worst` for 5.30).

### Reported, not deciding (the same comparisons and seeds as 5.30)

| | E at 64 flops |
|---|---|
| flopset-5.31-v1, set 1 / set 2 | 1.114 / 1.080 |
| flopset-5.30-v1, set 1 / set 2 | 1.263 / 1.350 |
| 1,000 random sets of 64 flops: median [5%, 95%] | 1.476 [1.003, 2.164] |
| share of those random sets at least as good: 5.31 / 5.30 | 10.9% / 8.3% against 24.6% / 34.9% |
| 5.26 random sets A, B (50 flops), H (64) | 2.008, 1.951, 1.640 |
| all 164 reference flops | 0.763 |
| `EM.flopSubset(64)` of 5.19 (stratified by texture and high card) | 0.875 |

* The new sets rank higher among random sets of the same size than the 5.30 sets did. Still, about one random set in
  ten is as good.
* The 5.19 subset of 64 flops does better on this measure (0.875). It is not eligible as a set here: 8 of its flops
  are reference flops, and it was never built in two disjoint copies. It does suggest that stratifying by high card
  as well might help. That is not tested here.
* Second moment (the 5.30 measure) at 64: 1.244 / 1.328 (random median 1.642).
* Equity against a random hand, in sample, at 64: E 0.876 / 0.903.

## Item 3: the generality check again (exact equity, 8 pots; reported, not deciding)

E and M (points) of the two sets of 64 flops on the eight heads-up pots of chart E with the most deals, against the
exact all-flop equity of each pot. The random column is 200 random sets of 64 flops, the same draws as in 5.30.

| Pot | Share of deals | 5.31 E, set 1 / set 2 | 5.30 E | 5.31 M | 5.30 M | correlation 5.31 / 5.30 | random sets: median [5%, 95%] |
|---|---|---|---|---|---|---|---|
| SB Limp, BB Check | 9.95% | 0.646 / 0.608 | 0.925 / 0.842 | 3.02 / 3.61 | 3.88 / 3.82 | 0.49 / 0.81 | 1.514 [1.145, 2.087] |
| BTN Raise 2, BB Call 1 | 5.48% | 1.114 / 1.080 | 1.263 / 1.350 | 3.16 / 3.20 | 3.94 / 4.10 | 0.83 / 0.92 | 1.534 [1.044, 2.112] |
| CO Raise 2, BB Call 1 | 4.92% | 1.248 / 1.305 | 1.441 / 1.499 | 3.30 / 3.20 | 4.01 / 4.18 | 0.85 / 0.92 | 1.513 [1.022, 2.186] |
| HJ Raise 2, BB Call 1 | 4.62% | 1.307 / 1.454 | 1.487 / 1.525 | 3.35 / 3.22 | 4.10 / 4.38 | 0.88 / 0.92 | 1.516 [1.032, 2.195] |
| UTG Raise 2, BB Call 1 | 3.88% | 1.348 / 1.585 | 1.564 / 1.543 | 3.41 / 3.42 | 4.16 / 4.33 | 0.90 / 0.92 | 1.479 [1.013, 2.144] |
| SB Limp, BB Raise 3, SB Call 2 | 1.85% | 1.094 / 0.993 | 1.200 / 1.257 | 3.09 / 3.43 | 3.96 / 4.03 | 0.77 / 0.89 | 1.571 [1.060, 2.219] |
| SB Raise 3, BB Call 2 | 1.02% | 1.164 / 0.943 | 1.199 / 1.311 | 3.09 / 3.39 | 4.12 / 3.88 | 0.79 / 0.90 | 1.510 [1.016, 2.191] |
| UTG Raise 2, SB Call 1.5 | 0.66% | 1.990 / 2.592 | 2.277 / 2.020 | 5.94 / 6.37 | 7.10 / 5.89 | 0.93 / 0.95 | 1.508 [1.004, 2.356] |

* Set 1 of 5.31 is lower than set 1 of 5.30 on all eight pots.
* Set 2 of 5.31 is lower than set 2 of 5.30 on six pots. It is higher on UTG against the BB (1.585 against 1.543) and
  on UTG against the SB (2.592 against 2.020).
* M is lower on 15 of the 16 set-and-pot pairs. The exception is set 2 on UTG against the SB.
* **UTG against the SB is still the worst pot.** Both sets are worse there than a typical random set, and set 2 of
  5.31 is worse than any 5.30 set. The worst class there is UTG JJ for both sets.
* The correlation of the two sets' errors is lower on every pot. It is lowest on the limped pot (0.49), and still
  0.77 to 0.93 on the raised pots.

Files: `validation/5.31/item10/general.json` (5.31) and `general-530-beside.json` (5.30's sets through the same code;
its E and M are those of the 5.30 report).

## Item 4: item 11 again on the new set (P11, V11, A11 of 5.30, unchanged)

### What was run, as written before

Everything of item 11 of 5.30, with the flops and weights of flopset-5.31-v1:
* **the pot:** six-max, 25 bb, 0.1 bb ante; BTN opens to 2 bb, BB calls;
* **the solver:** `tools/pf519.js` flopJob, unchanged (bets of 33% of the pot on the flop, 75% on the turn and river,
  raises all-in, until 0.5% of the pot or 150 iterations);
* **the reference uR:** the same 164 random flop solves of 5.26;
* **the aggregation:** set-5.30-v1 (num and den summed with the flop weights);
* **the errors:** werr of 5.26 in points²; the same bootstrap (2,000 resamples over the 164 reference flops, seed
  5300002).

The run: `node source/tools/pf531.js solve`, then `bench`, on the development machine, 3 solves at a time, 66 minutes
for all 131 (21:48 to 22:54 UTC), with the baseline self-tests and regression running beside it. All 131 results are in
`validation/5.31/item11/flop-results.tar.gz`; the logs are beside it.

### P11 (precondition): PASS

Draw 1 of set A (JhJsTd), draw 51 of set B (7h7s4s) and draw 101 of set H (Js8h3h), solved again: each gave the stored
num and den of 5.26, all 676 numbers identical, at the same iteration count. The stored reference was used.

### V11: PASS

| Values | MSE against uR (points²), 5.31 | 5.30 |
|---|---|---|
| 5.18 estimate e | 28.45 | 28.45 |
| **set 1, u1** | **9.70** | 13.73 |
| **set 2, u2** | **9.92** | 12.56 |

| | D = MSE(e, uR) − MSE(u_i, uR), 5.31 | 95% interval | 5.30 |
|---|---|---|---|
| set 1 | 18.75 | [9.08, 27.50] | 14.72 [3.26, 24.79] |
| set 2 | 18.53 | [9.57, 26.84] | 15.89 [2.46, 27.42] |

Both lower bounds are above zero.

### A11: PASS

| Pair | MSE (points²), 5.31 | 5.30 |
|---|---|---|
| **u1 against u2** | **4.00** | 3.30 |
| u1 against e | 32.38 | 35.09 |
| u2 against e | 27.57 | 37.99 |

The two sets of 5.31 are a little further apart than those of 5.30 (4.00 against 3.30), as one would expect if they
share less of their error. Each is nearer the reference.

### Verdict: **item 4 PASSES**

### Reported, not deciding (listed in the plan)

**Mean absolute differences in points** (both players, then BB / BTN):

| Pair | 5.31 both | 5.31 BB / BTN | 5.30 both |
|---|---|---|---|
| u1 – u2 | 1.44 | 1.61 / 1.27 | 1.27 |
| u1 – uR | 2.26 | 2.57 / 1.94 | 2.93 |
| u2 – uR | 2.34 | 2.48 / 2.21 | 2.81 |
| e – uR | 3.61 | 3.39 / 3.83 | 3.61 |
| u1 – e | 3.68 | 3.81 / 3.55 | 4.05 |
| u2 – e | 3.60 | 3.58 / 3.61 | 4.27 |

* **The reference split in two** (odd and even draws, 82 flops each) is unchanged: 4.32 points apart (MSE 29.91).
  Part of each set's distance to uR is uR's own noise.
* **fit-5.26-v1 refitted on each set, with flop weights:** D = 14.99 [6.47, 22.74] on set 1 and 12.83 [4.79, 20.07]
  on set 2 (5.30: 10.40 and 10.82); MSE against uR 13.46 and 15.62; mean absolute difference to the reference 2.80 and
  3.05 points. The fit stopped at its 200-iteration cap on both sets, as in 5.30. As in 5.30, the fitted shape is worse
  than the set's own values.
* **Flops in both releases' sets:** 23 (12 in set 1, 11 in set 2). Each was solved again, not copied, and gave the
  stored 5.30 result number for number (`same530.json`).
* **The solves:**

| Solves | Count | Iterations | Largest exploitability (% of pot) | Mean seconds (3 at a time, 4 processors) | 5.30 |
|---|---|---|---|---|---|
| set 1 | 64 | 60 to 80 | 0.496 | 90.4 | 131 |
| set 2 | 64 | 60 to 90 | 0.498 | 91.0 | 109 |
| P11 | 3 | 60 to 70 | 0.476 | 79.7 | 86 |
| reference (5.26) | 164 | 50 to 90 | 0.500 | 105 | 105 |

Every solve stopped below 0.5% of the pot.

### After the result: the shared-error diagnostic of 5.30, again (it decides nothing)

Computed by `node source/tools/pf530.js bias`, unchanged (`validation/5.31/item11/bias.json`, checked by the regression
suite).

**1. On exact equity:**

| Comparison | E (points), 5.31 | 5.30 |
|---|---|---|
| set 1 against all flops | 1.114 | 1.263 |
| set 2 against all flops | 1.080 | 1.350 |
| the 164 reference flops against all flops | 0.763 | 0.763 |
| set 1 against set 2 | 0.640 | 0.474 |
| correlation of the two sets' signed errors, against all flops | **0.827** | 0.919 |
| the same, against the 164 reference flops | 0.804 | 0.894 |

* The sets are further from each other and nearer the truth. They share less, but still most, of their error.
* All 164 random flops together (0.763) are still nearer the exact value than either set of 64.

**2. On the solved values:** the correlation of u1 − uR with u2 − uR is 0.795 (5.30: 0.874). It includes uR's own
noise, which is common to both differences.

**3. The rough split of 5.30, again.** It rests on the same two unproven assumptions:
* the reference's own error is independent of the sets' errors;
* that error is a quarter of the squared difference of the reference's two halves.

| Values | MSE against the all-flop value (points²), 5.31 | 5.30 |
|---|---|---|
| reference uR (164 random flops) | 7.5 | 7.5 |
| set 1 | 2.2 | 6.3 |
| set 2 | 2.4 | 5.1 |
| 5.18 estimate | 21.0 | 21.0 |
| shared error of the two sets | 0.3 | 4.0 |
| correlation of the sets' own errors | 0.14 | 0.71 |

Read with care. The sets' numbers are differences of two larger, noisy numbers (9.7 − 7.5): a small error in the
assumed noise of uR moves them a lot. What the table supports is the direction: on the solved values the stratified sets
are nearer the truth and share less of their error than the 5.30 sets. It does not support the sizes.

**4. A fixed set against a random set of the same size**, each measured against the reference flops outside that random
set (MSE, points²):

| Against | Random set | Set 1, 5.31 | Set 2, 5.31 | Set 1, 5.30 | Set 2, 5.30 | Estimate |
|---|---|---|---|---|---|---|
| the 114 flops of B and H | A (50 flops): 61.3 | 16.5 | 17.9 | 22.5 | 21.3 | 32.6 |
| the 114 flops of A and H | B (50 flops): 30.4 | 12.6 | 11.5 | 16.0 | 16.5 | 28.7 |
| the 100 flops of A and B | H (64 flops): 42.0 | 14.8 | 15.2 | 17.2 | 14.2 | 39.3 |

The 5.31 sets are nearer than the 5.30 sets in 5 of the 6 comparisons; set 2 against the flops of A and B is the
exception (15.2 against 14.2).

## Item 5: decision D531

The rule, fixed in the plan: flopset-5.31-v1 replaces flopset-5.30-v1 for later work if and only if
* (a) item 4 passes, **and**
* (b) its exact E at the benchmark pot, at its own K*, is below that of flopset-5.30-v1, set by set: E(set 1) <
  1.263183576784447 and E(set 2) < 1.3501780368192278.

| Part | Numbers | Holds? |
|---|---|---|
| (a) item 4 | P11, V11 and A11 all pass | **yes** |
| (b) set 1 (pool 1) | 1.114456 < 1.263184 | **yes** |
| (b) set 2 (pool 2) | 1.080041 < 1.350178 | **yes** |

**Decision: flopset-5.31-v1 replaces flopset-5.30-v1 for later work.** Both parts of the rule hold. "Later work" is the
set any Stage A of `EXTENSION-PROPOSAL-5.30.md` would use. Nothing in 5.31 uses either set for a chart.
flopset-5.30-v1 keeps its bytes (`source/tools/kit530/flopset.json`), so everything of 5.30 can still be recomputed.

The decision is recomputed from the two reports by the regression suite (`validation/5.31/item11/decision.json`).

## Item 6: the proposal's solve counts and runtime

The rule: `EXTENSION-PROPOSAL-5.30.md`'s counts and runtime are updated, in a new `EXTENSION-PROPOSAL-5.31.md`, only if
this release changes them:
* the counts change only if the retained set has K* other than 64 (per pot: 2 K* + 164 solves);
* the runtime changes only if the retained set's mean solve time in item 4 lies outside the 86 to 131 s of 5.30.

| | Retained set (flopset-5.31-v1) | Rule | Changes the proposal? |
|---|---|---|---|
| K* | 64 | other than 64 | no |
| mean solve time | 90.7 s over its 128 solves (set 1 90.4 s, set 2 91.0 s) | outside 86 to 131 s | no |

**So the proposal stands as written:** 292 solves a pot, 2,044 for the seven Stage A pots, about 10 to 19 hours on your
PC (estimated, not measured there). No `EXTENSION-PROPOSAL-5.31.md` is written, and `EXTENSION-PROPOSAL-5.30.md` keeps
its bytes.

One thing in it is now out of date by D531, not by item 6: its section 2 names flopset-5.30-v1 as the default set. By the
rule of this plan, any Stage A would use flopset-5.31-v1 instead. Its section 2 also proposed the stratified set as the
first step; that step is now done.

**Stage A is not started.**

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* The stored exact equities of 5.30 recompute bit for bit on 20 flop classes of each file. Their all-flop average is
  the preflop tables (P10).
* The stratified k-medoids:
  * as one stratum, it is the 5.30 k-medoids bit for bit (every size, both pools);
  * within each stratum of the shipped sets, no single swap helps;
  * rebuilt from the stored equities, it gives the shipped set bit for bit.
* The S10 numbers and every E, M and correlation on exact equity are exact, with no sampling.
* P11: the code reproduces three stored 5.26 solves number for number. The 23 flops shared with 5.30 reproduce the stored
  5.30 solves number for number.
* The item 4 numbers and decision D531 can be recomputed from the stored solves (regression suite).
* Nothing that existed changed (B0, VALIDATION-5.31.md):
  * the engine, the hosts, mwcli, eqtime and the page have no source change;
  * every chart model trains to the 5.30 bytes;
  * every chart library, flopset-5.30-v1, `tools/pf530.js` and the 5.29 kit keep their bytes.

**Tested on the development machine (Linux, 4 processors):**
* items 1 to 4 as above, and the diagnostics after item 4.

The bootstrap intervals, the random-set comparisons and the held-out comparisons carry sampling error. The rough split of
the error rests on assumptions stated above.

**Tested under Wine and on a hosted Windows runner:**
* the delivered archive and its validation launcher, under Wine on this machine;
* the hosted runner: see WINDOWS-CI-5.31.md, after delivery. The 5.30 hosted run never started.

**Untested on your hardware:**
* all of 5.30 and 5.31;
* the 5.29 three-way measurement, which is running on your PC now.

**Untested anywhere:**
* fixed-set values on any pot other than the benchmark (the generality check is exact equity only, not solved values);
* eight-max, other stacks and three-way pots;
* a set stratified by high card as well as texture;
* any chart built from either set.

No percentage of GTO is stated.
