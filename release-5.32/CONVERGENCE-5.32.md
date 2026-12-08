# EightMax 5.32: measurements and decisions

All rules are in `plan-5.32.json`. The plan was committed to the development branch (commit `cae806b`, 14:07:38 UTC)
before anything was measured or fitted:
* the first spot check of the stored equities ran at 14:09;
* the flop set was built at 14:10;
* the three-way fit ran at 14:13;
* the first item 11 solve ran after that.

The plan has no amendment. Proven, tested and untested are kept apart at the end. No percentage of GTO is stated.

5.32 has four parts:
1. a flop set stratified by high card as well (development machine only);
2. the Stage A kit for your PC;
3. a three-way correction with one value per role, and its test kit for your PC;
4. a status report.

No chart is built or shown first. Library 5.18 stays first.

## Summary

| Part | Rule (written before) | Result |
|---|---|---|
| inputs | the stored exact equities of 5.30 are used only if 20 flop classes (seed 5320002) recompute bit for bit | **PASS** for both files (33,800 and 175,760 numbers, 0 different) |
| 1: the set | flopset-5.32-v1: the k-medoids of 5.30 inside texture × high-card-group strata (A, K, QJ, T9), each stratum keeping its weight share exactly; 64 flops; two disjoint sets; none of the 164 reference flops | **built**: 15 strata a set (monotone K-high merged into A-high: it got no flop) |
| 1: P10 | the exact all-flop equity equals the preflop tables | **PASS** (largest difference 1.97e-6) |
| 1: S10 | the smallest K at which both sets have E ≤ 0.25 and M ≤ 1.0 point | **NOT MET** at any size; K* = 64. At 64: E **0.656 and 0.620** (5.31: 1.114 and 1.080; 5.30: 1.263 and 1.350) |
| 1: generality | 8 pots, exact equity | mean E **0.694 and 0.614** (5.31: 1.239 and 1.320) |
| 1: P11 | three 5.26 reference flops solved again give the stored numbers | **PASS** (identical) |
| 1: V11 | both sets nearer the 164-flop reference than the 5.18 estimate | **PASS**: MSE 10.66 and 11.11 against 28.45 points²; D 17.79 [5.11, 30.72] and 17.34 [3.31, 31.24] |
| 1: A11 | the two sets agree with each other more closely than either agrees with the estimate | **PASS**: 6.90 against 32.97 and 37.27 |
| 1: D532 | flopset-5.32-v1 replaces flopset-5.31-v1 only if (1) item 11 passes, (2) its exact E at the benchmark pot is below 1.114 and 1.080 set by set, and (3) its mean exact E over the eight generality pots is lower for each set | **flopset-5.32-v1 replaces flopset-5.31-v1**: all three hold |
| 2 | the Stage A kit on the set D532 kept: 7 pots × 292 solves = 2,044; rules F1 to F6, the chance count, "fewer than three passing pots: stop" | **built and tried** (quick trials on Linux and under Wine; the hosted runner: WINDOWS-CI-5.32.md); it runs on your PC |
| 3: shape | a (one value per role) or b (per role and depth), the one with the lower leave-one-pot-out error; b only if strictly lower | **b** (68.73 against 72.61, MSE × 1e4) |
| 3: values | fitted on your 5.29 results (8 pots, 256 flops) | SB 25 bb **+7.27**, SB 40 bb **+4.35**, BB 25 bb **−4.57**, BB 40 bb **+1.09** points (taken from the role seat; negative = given to it) |
| 3: P532 | with every value 0 the model is the 5.18 estimate, at every three-way pot of the four charts | **PASS**: 170 pots, 86,190 shares, 0 different |
| 3: test | 8 new pots, 32 new flops, rule H532 | **not run yet**: it runs on your PC |
| 4 | status only | BB chip and note: done (5.25); BB range after the SB raises: tested (5.25); limped rake factor: **not done** |

In plain terms:
* **Stratifying by high card as well removed the ace-high excess and the shared error of the two sets.**
  * The ace-high weight is 22.7% in each set (all flops: 21.7%; 5.31: 32.8% and 33.9%).
  * The exact error at the benchmark pot fell from 1.11 and 1.08 to 0.66 and 0.62 points.
  * The two sets' errors correlate at 0.17, against 0.83 in 5.31.
  * The mean error over the eight generality pots fell from 1.24 and 1.32 to 0.69 and 0.61. UTG against the SB, the
    worst pot of 5.30 and 5.31, went from 1.99 and 2.59 to 0.73 and 0.57.
* **By the rule written first, flopset-5.32-v1 replaces flopset-5.31-v1.** Stage A is built on it.
* **What got worse is reported plainly:**
  * On the solved values of the benchmark pot the new sets are a little farther from the 164-flop reference than the
    5.31 sets (MSE 10.66 and 11.11 against 9.70 and 9.92). Their V11 lower bounds are lower (5.11 and 3.31 against
    9.08 and 9.57).
  * One generality pot, SB Limp BB Check, is worse than in 5.31 (0.84 and 0.71 against 0.65 and 0.61).
  * The largest single class error at the benchmark pot is larger in set 1 (4.28 points, BB 92s, against 3.16 in 5.31).
  * Below 32 flops the new strata do worse than both earlier sets.
* **The criterion S10 is still not met at any size.**
* **Part 3:** the 5.29 data say the 5.18 estimate gives the SB cold-caller too much of the pot and, at 25 bb, the BB
  behind an in-position caller too little. The fitted correction removes most of that bias on the eight pots it was
  fitted on. Those pots have been seen, so that is not evidence. **The test on eight fresh pots runs on your PC**
  (rule H532).

## Inputs: the stored exact equities of 5.30, spot-checked

As in 5.31: item 10 and the generality check read the exact flop equities that 5.30 computed. The plan allowed this only
if 20 flop classes, drawn by mulberry32 seeded 5320002, computed again with `tools/pf530.js flopEquity` (unchanged),
reproduce every stored number bit for bit.

| File | Numbers compared | Different |
|---|---|---|
| benchmark pot (`validation/5.30/item10/equity.bin`) | 33,800 | **0** |
| 8 generality pots (118 MB, kept on the development machine as in 5.30) | 175,760 | **0** |

Files: `validation/5.32/item10/spotcheck-benchmark.json`, `spotcheck-generality.json`.

## Part 1: flopset-5.32-v1

### The method, as written before measuring

Everything of flopset-5.31-v1 is kept, except that each texture stratum is split by the flop's highest card:
* **Groups:**
  * A: ace-high;
  * K: king-high;
  * QJ: queen- or jack-high;
  * T9: ten-high or lower.
* **Allocation:**
  * K is shared among the textures by the largest-remainder rule of 5.31 (unchanged).
  * Each texture's flops are shared among its groups by largest remainder on their raw weights (ties to the lower index).
* **The small-stratum rule:**
  * A group that gets no flop, or whose pool holds fewer candidates than its allocation, is merged with its neighbour
    of smaller raw weight. Then the texture is allocated again.
  * At 64 flops this happens once. Monotone has 3 flops for four groups, so K-high (no flop) merges into A-high.
* **Per stratum:**
  * the same embedding, distance, greedy build, swap sweeps, tie rules and stopping rule;
  * each stratum's flop weights add up to its raw weight exactly.
* **The sets:** the two disjoint pools of 5.30 (none of the 164 reference flops), one set from each.

The strata at 64 flops (both sets alike):

| Texture | A | K | QJ | T9 | Raw weights |
|---|---|---|---|---|---|
| paired (11) | 2 | 1 | 3 | 5 | 580 / 532 / 920 / 1,764 |
| monotone (3) | 1 (A and K merged) | | 1 | 1 | 484 / 324 / 336 |
| two-tone (30) | 7 | 6 | 8 | 9 | 2,376 / 1,980 / 2,916 / 3,024 |
| rainbow (20) | 4 | 4 | 6 | 6 | see `flopset.json` |

Each set is 64 flops with whole weights adding up to 22,100. The texture totals are 3,796 / 1,144 / 10,296 / 6,864, the
same as 5.31. Shipped as `source/tools/kit532/flopset.json`.

### Item 10 again (P10, S10 of 5.30, unchanged)

P10 passes (the exact all-flop equity equals the preflop tables to 1.97e-6). E and M are the π-weighted mean and the
largest absolute error, in points, of each set's exact range-against-range equity against all 1,755 flops, at the
benchmark pot (six-max 25 bb, BTN raises 2, BB calls).

| K | 5.32 E set 1 / 2 | 5.32 M set 1 / 2 | 5.32 correlation | 5.31 E | 5.31 correlation | 5.30 E | 5.30 correlation |
|---|---|---|---|---|---|---|---|
| 16 | 3.395 / 2.973 | 13.56 / 11.31 | 0.844 | 2.052 / 2.002 | 0.711 | 0.978 / 0.989 | 0.398 |
| 24 | 1.471 / 1.463 | 6.53 / 9.25 | 0.637 | 1.217 / 1.145 | 0.554 | 1.030 / 0.737 | 0.476 |
| 32 | 1.121 / 1.214 | 4.87 / 6.15 | 0.423 | 1.005 / 1.244 | 0.292 | 0.722 / 0.741 | 0.622 |
| 48 | 0.979 / 0.843 | 4.83 / 3.46 | 0.387 | 0.834 / 1.135 | 0.665 | 1.267 / 1.301 | 0.787 |
| **64** | **0.656 / 0.620** | 4.28 / 2.61 | **0.165** | 1.114 / 1.080 | 0.827 | 1.263 / 1.350 | 0.919 |

* **S10: NOT MET** at any size (the threshold is E ≤ 0.25 and M ≤ 1.0 point for both sets). K* = 64 by the rule.
* **Worst classes at 64:** BB 92s (set 1) and BB T7o (set 2). Offsuit aces are no longer the worst.
* **Against random sets:** none of 1,000 random 64-flop sets (seed 5300003) is as good as either set. The random sets
  have E 1.00 at the 5th percentile, 1.48 at the median and 2.16 at the 95th.
* **At 16 and 24 flops the new strata are worse** than both earlier sets: with 15 strata, the small sizes give most
  strata one flop.

**Ace-high weight (asked for):**

| | Set 1 | Set 2 |
|---|---|---|
| 5.32 at 16 and 24 flops | 28.1% | 28.1% |
| 5.32 at 32, 48 and 64 flops | **22.7%** | **22.7%** |
| 5.31 at 64 | 32.8% | 33.9% |
| 5.30 at 64 | 35.3% | 34.5% |
| all 1,755 flops | 21.7% | |

The remaining 1.0 point comes from the monotone merge: the one monotone flop for A and K together is ace-high in both
sets and carries the K-high monotone weight too.

### The generality check (exact equity, 8 pots; reported, and condition 3 of D532)

| Pot | Share of deals | 5.32 set 1 / 2 | 5.31 set 1 / 2 | 5.30 set 1 / 2 |
|---|---|---|---|---|
| SB Limp, BB Check | 9.95% | 0.840 / 0.711 | 0.646 / 0.608 | 0.925 / 0.842 |
| BTN Raise 2, BB Call 1 (benchmark) | 5.48% | 0.656 / 0.620 | 1.114 / 1.080 | 1.263 / 1.350 |
| CO Raise 2, BB Call 1 | 4.92% | 0.680 / 0.598 | 1.248 / 1.305 | 1.441 / 1.499 |
| HJ Raise 2, BB Call 1 | | 0.663 / 0.610 | 1.307 / 1.454 | 1.487 / 1.525 |
| UTG Raise 2, BB Call 1 | | 0.678 / 0.582 | 1.348 / 1.585 | 1.564 / 1.543 |
| SB Limp, BB Raise 3, SB Call 2 | | 0.652 / 0.639 | 1.094 / 0.993 | 1.200 / 1.257 |
| SB Raise 3, BB Call 2 | | 0.651 / 0.588 | 1.164 / 0.943 | 1.199 / 1.311 |
| **UTG Raise 2, SB Call 1.5** (asked for) | | **0.729 / 0.565** | 1.990 / 2.592 | 2.277 / 2.020 |
| **mean over the 8 pots** | | **0.6935 / 0.6142** | 1.2389 / 1.3199 | |

The new sets are lower than the 5.31 sets on 7 of the 8 pots, set by set. They are higher on SB Limp, BB Check, the
most frequent pot.

### Item 11 again (P11, V11, A11 of 5.30, unchanged)

131 flop solves (64 + 64 set flops and 3 reference flops for P11) with `tools/pf519.js flop`, unchanged, against the
164 reference solves of 5.26.

| | 5.32 | 5.31 | 5.30 |
|---|---|---|---|
| P11 | PASS (identical) | PASS | PASS |
| MSE × 1e4 against the reference: estimate | 28.45 | 28.45 | 28.45 |
| MSE × 1e4: set 1 / set 2 | 10.66 / 11.11 | 9.70 / 9.92 | 13.73 / 12.56 |
| V11 D1 [95% interval] | 17.79 [5.11, 30.72] | 18.75 [9.08, 27.50] | 14.72 [3.26, 24.79] |
| V11 D2 [95% interval] | 17.34 [3.31, 31.24] | 18.53 [9.57, 26.84] | 15.89 [2.46, 27.42] |
| A11: MSE(u1, u2) against MSE(u1, e), MSE(u2, e) | 6.90 against 32.97, 37.27 | 4.00 against 32.38, 27.57 | 3.30 |
| verdict | **PASS** | PASS | PASS |

* **Same flops:** the 18 flops that are in both flopset-5.31-v1 and flopset-5.32-v1 were solved again and are
  identical to the 5.31 solves, number for number (`same531.json`).
* **Reported, not deciding** (the shared-error diagnostic of 5.30, `bias.json`):
  * The correlation of the two sets' signed errors is 0.165 against all flops on exact equity (5.31: 0.827).
  * On the solved values it is 0.68 against the 164-flop reference (5.31: 0.80).
  * The rough split of 5.30 puts the correlation of the sets' own errors at −0.02. As in 5.31, that split rests on
    unproven assumptions.
  * On held-out reference flops both sets are nearer than a random set of the same size in all six comparisons.

### Decision D532

| Condition | Set 1 | Set 2 | Holds |
|---|---|---|---|
| 1. item 11 passes | | | yes (P11, V11, A11 all pass) |
| 2. exact E at the benchmark pot below 1.114 / 1.080 | 0.656 | 0.620 | yes |
| 3. mean exact E over the 8 generality pots below 1.239 / 1.320 | 0.694 | 0.614 | yes |

**flopset-5.32-v1 replaces flopset-5.31-v1.** flopset-5.31-v1 keeps its bytes (`tools/kit531/flopset.json`).

## Part 2: Stage A on your PC

### What it is

Stage A of `EXTENSION-PROPOSAL-5.30.md`, on flopset-5.32-v1. It covers the 7 unsolved heads-up pots of six-max 25 bb,
most frequent first. Each pot is solved on the 64 + 64 set flops and on the 164 reference flops at that pot's ranges:
292 flop solves a pot, 2,044 in all.

The pots: SB Limp, BB Check; CO, HJ and UTG against the BB; SB Limp, BB Raise, SB Call; SB Raise, BB Call; UTG
against the SB.

### Its rules, written before

* **F1, per pot:** V11 and A11 of 5.30 on that pot, against its own 164-flop reference (bootstrap 5300002). The pot
  passes if both pass.
* **The chance count:**
  * If no pot gained anything, each pot passes V11 by chance with probability at most about 2.5%.
  * Expected passes by chance among 7: at most 0.175.
  * The chance of 3 or more: at most 0.058 under any dependence between pots (Markov's inequality); about 0.0005 if
    the pots were independent.
* **Stop rule:** fewer than three of the 7 pots passing F1 means stop. The benchmark pot is not counted.
* **F2 to F5 (later releases, not run in 5.32):**
  * F2: twin charts;
  * F3: convergence at 0.0015 bb a hand;
  * F4: range movement, at most two rounds;
  * F5: B0.
* **F6, your PC:**
  * (a) the results zip recomputes here to the same verdicts, bit for bit;
  * (b) the launcher's own checks pass;
  * reported, not deciding: the first 6 solves of each pot, made on the development machine, are compared with your
    PC's number for number.

### The launcher

`Run 5.32 Stage A on this PC.bat` runs `source\tools\kit532a\run.ps1` and `source\tools\pc532a.js`.

| Requirement | How it is met |
|---|---|
| resumable | every finished solve is kept (written to a .tmp file and renamed); a rerun goes on where it stopped |
| at most 6 flop solves at a time, inside the thread limit | J = max(1, min(6, N)) single-threaded solves, N the thread limit of 5.28 |
| one pot finished before the next, most frequent first | yes; inside a pot the jobs alternate set 1, set 2, reference |
| times its first 6 solves and prints an estimate | yes, then a measured estimate after every solve |
| quick trial | `-Quick`: the first 6 jobs of pot 1, a report marked NO VERDICT |
| one results zip whenever it stops | written at the end, after every pot, every 30 minutes, on an error, and on Ctrl+C or closing the window; it holds the raw num and den of every solve |

### Runtime on your PC (an ESTIMATE, not measured on your PC)

Measured on the development machine (Intel Xeon at 2.30 GHz, 4 logical processors), three at a time: the first 6 solves
of every pot (`kit532a/devtimes.json`).

| Pot | Mean seconds a solve | Hours at 6 at a time |
|---|---|---|
| 1 SB Limp, BB Check | 217 | 2.9 |
| 2 CO Raise 2, BB Call 1 | 66 | 0.9 |
| 3 HJ Raise 2, BB Call 1 | 70 | 0.9 |
| 4 UTG Raise 2, BB Call 1 | 58 | 0.8 |
| 5 SB Limp, BB Raise 3, SB Call 2 | 58 | 0.8 |
| 6 SB Raise 3, BB Call 2 | 117 | 1.6 |
| 7 UTG Raise 2, SB Call 1.5 | 39 | 0.5 |
| **all 2,044 solves** | 89.5 on average | **8.5** |

**Estimate for your PC: about 8.5 hours at the default thread limit (12 of 24 logical processors, so 6 solves at a
time), and somewhere between about 6 and 13 hours.**
* **Where the range comes from:**
  * Only the first 6 flops of each pot were timed here.
  * Your PC's speed per thread on this solver has never been measured. On the native engine, your 5.29 three-way run
    was about as fast per thread as this machine.
* **Measured, not guessed, once it runs:** the launcher prints a measured estimate after its first 6 solves and after
  every solve.

## Part 3: the three-way correction with one value per role

### Data

Your filed 5.29 results: 8 pots × 32 flops = 256 solves, `release-5.29/pc-results/EightMax-5.29-pc-results.zip`, kept
byte for byte. A copy is in `validation/5.32/threeway/` so the regression suite can rerun the fit.

C7 was NOT CONSISTENT:
* SB-caller pots: −6.14 [−8.16, −3.51] points;
* in-position-caller pots: +2.06 [0.49, 4.34] points.

### What can be measured, stated before fitting

`mwcli --ev` values only the seat that acts at a node, conditional on reaching it. An exact gain query on all three
seats of one three-way flop exceeded the engine's visit limit (2,000,000,000) after 105 s. So:
* the first seat's per-hand values are measured;
* the other two seats are known only through their sum (the three shares add up to 1 with no rake).

"Use all three seats' measured shares" is therefore met as follows. The role seat (the first to act after the flop) is
measured per hand; the other two are measured as a sum. Where the moved share goes is stated next.

### The model: pf-5.32-3r-v1 (a new identifier; pf-5.29-3w-v1 is unchanged)

* **Roles:**
  * **SB:** an open raise, the SB cold-calls, the BB calls.
  * **BB:** an open raise, a call by a seat that is not a blind (so in position), the BB calls.
  * **Every other three-way pot has no role and is not corrected.**
* **The correction:** a share d (in points of the pot) is taken from the role seat's range-mean share and given to
  the other two seats, in proportion to their estimated range means. So the three shares add up as before. Negative d
  gives the role seat more.
* **Per hand:**
  * a seat that receives moves each hand's share toward 1 by the same fraction;
  * a seat that gives moves each hand's share toward 0 by the same fraction.
  * Every share stays in [0, 1].
* **With every value at 0 it is the 5.18 estimate, value for value (P532: PASS).** The check covers 170 three-way pots
  of the four charts (20 of role SB, 42 of role BB, 108 without a role): 86,190 shares, 0 different
  (`validation/5.32/threeway/zero.json`). The quick check repeats it on six-max 25 bb: 22 pots, 11,154 shares, run by
  the PC kit and the regression suite.
* **Where it lives:** a tool-level value model (`tools/pf532t.js`). The trainer (`web/lib_deep.js`) keeps its bytes:
  its three-way values are computed in an internal closure. A chart with this model needs a page change in a later
  release.

### Shape choice (leave one pot out, the rule written first: b only if strictly lower)

| Shape | Values | LOPO error (MSE × 1e4) |
|---|---|---|
| a: one value per role | SB +5.81, BB −2.27 | 72.61 |
| **b: per role and depth** | SB 25 bb **+7.27** [4.5, 9.5]; SB 40 bb **+4.35** [2.0, 6.0]; BB 25 bb **−4.57** [−7.0, −2.5]; BB 40 bb **+1.09** [−2.0, 3.0] | **68.73** |

The intervals are information intervals: the values refitted on 2,000 resamples of the flops (seed 5320004). They are
not tests. The BB 40 bb value is not distinguishable from 0.

Bias of the role seat on the eight fit pots (points), before → after (seen data, NOT evidence):

| Pot | Role | Before | After |
|---|---|---|---|
| 1 | SB 25 | −8.86 | −1.59 |
| 2 | BB 25 | +5.04 | +0.47 |
| 3 | SB 40 | −5.07 | −0.72 |
| 4 | BB 40 | −1.38 | −0.29 |
| 5 | SB 25 | −5.82 | +1.45 |
| 6 | BB 25 | +3.81 | −0.75 |
| 7 | SB 40 | −4.81 | −0.46 |
| 8 | BB 40 | +0.78 | +1.86 |

Pot 8 gets worse (MSE 76.43 → 77.53).

### The test on fresh pots (rule H532, written first; runs on your PC)

* **The pots:** for each chart and role, the most frequent three-way pot that is not one of the eight 5.29 pots and not
  the 5.26 pot. That gives 8 pots, across all four charts, both roles and both depths.

  | Pot | Chart | Role | Line | Share of deals |
  |---|---|---|---|---|
  | 1 | 6-max 25 bb | SB | UTG Raise 2, SB Call 1.5, BB Call 1 | 0.301% |
  | 2 | 6-max 25 bb | BB | HJ Raise 2, BTN Call 2, BB Call 1 | 0.144% |
  | 3 | 6-max 40 bb | SB | UTG Raise 2.2, SB Call 1.7, BB Call 1.2 | 0.281% |
  | 4 | 6-max 40 bb | BB | HJ Raise 2.2, BTN Call 2.2, BB Call 1.2 | 0.157% |
  | 5 | 8-max 25 bb | SB | HJ Raise 2, SB Call 1.5, BB Call 1 | 0.251% |
  | 6 | 8-max 25 bb | BB | UTG+1 Raise 2, BTN Call 2, BB Call 1 | 0.139% |
  | 7 | 8-max 40 bb | SB | MP Raise 2.2, SB Call 1.7, BB Call 1.2 | 0.230% |
  | 8 | 8-max 40 bb | BB | MP Raise 2.2, BTN Call 2.2, BB Call 1.2 | 0.148% |

* **The flops:** 32 new flops (seed 5320001), none of the 5.29 kit's.
* **The rule:** D_q = MSE_q(5.18 estimate) − MSE_q(corrected), for the role seat against the solved shares. Pooled D is
  the mean over the counted pots, with a bootstrap over the 32 flops (seed 5320003).
* **PASS** if the 95% lower bound of the pooled D is above 0 **and** no role is made worse (each role's mean D ≥ 0).
  At least 7 of the 8 pots must converge.

### Runtime and budget

* **Estimate:** about 16 hours at 12 threads, and between about 14 and 21 hours.
  * Your PC measured 15.9 hours for the 5.29 run: 256 solves of the same method at 100 million deals, 12 threads.
  * This run has the same number of solves, deals and threads, on new pots. Not measured for these pots.
* **Would fewer deals or flops still decide the rule?** Asked to say this plainly:
  * **Fewer deals: probably, but it is not proven.** On your 5.29 data, refitting at 50 million deals chose the same
    shape and gave values within 0.2 points of the 100 million values (SB 25 bb 7.16 against 7.27, SB 40 bb 4.15
    against 4.35, BB 25 bb −4.54 against −4.57, BB 40 bb 1.00 against 1.09). That would about halve the run, to
    about 8 to 10 hours. But H532's convergence check compares the half-budget solve with the full one, and
    25 million deals was never measured. So whether the pots would still converge is unknown.
  * **Fewer flops: no.** On the first 16 flops only, the SB 25 bb value is 4.69 against 7.27 on all 32, a move larger
    than the gain the test looks for.
  * **The launcher runs the budget of the plan** (32 flops, 100 million deals). The plan is not amended.

### The lock between the two launchers

Each launcher opens `EightMax-5.32-pc.lock` in the release folder with no sharing and keeps it open until it ends. If
the other holds it, the launcher says which one and stops with exit 3, touching no result. Windows releases the file
however a process ends.

**Run Stage A first:**
* it is the less certain run: its estimate rests on the development machine's times only, while the three-way estimate
  rests on your PC's own 5.29 run. (The plan also calls it "the longer" run. That was written from the 10 to 19 hours of
  EXTENSION-PROPOSAL-5.30.md. With the times measured here it is the shorter: about 8.5 hours against about 16. The
  order does not rest on that reason.);
* its stop rule decides a whole line of work;
* its 7 pots hold 26.9% of the deals of six-max 25 bb (32.4% with the benchmark pot; the plan's "about 32%" counted
  the benchmark pot).

## Part 4: status only (nothing changed)

| Item | Status |
|---|---|
| the BB chip shown disabled in the First in row, with the note "BB wins if everyone folds" | **done** in 5.25 (`web/app.js`; tests `v525.test.js` and the page check `tools/pf_ui525.js` in Chromium) |
| the test that the BB's range appears after the SB raises | **done** in 5.25 ("BB's range appears after the small blind raises first in, at every depth", six- and eight-max, and the page check) |
| the rake factor for limped pots | **not done.** cash-5.28-pt-v1 keeps limped = 2.4, the table value. The 5.27 measurement was UNRESOLVED: 2.561 [2.458, 2.686], with all 16 solves stopped at the iteration limit (CONVERGENCE-5.28.md). The page says so |

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* The stored equities of 5.30 recompute bit for bit (spot checks) and average to the preflop tables (P10).
* Rebuilt from the stored equities, the code gives `kit532/flopset.json` and the item 10 report bit for bit
  (regression suite).
* Every E, M and correlation on exact equity is exact, with no sampling.
* P11 and the 18 flops shared with 5.31 reproduce the stored solves number for number.
* D532 recomputes from the stored reports.
* pf-5.32-3r-v1 at 0 is the 5.18 estimate (P532). The fit recomputes from your 5.29 zip to the shipped `fit.json`.
* Nothing that existed changed (B0, VALIDATION-5.32.md).

**Tested on the development machine (Linux, 4 processors):**
* Part 1, the fit, the test-pot rule and the flop draw.
* Both PC runners' quick trials, also under Wine with the official Windows Node.js.
* The bootstrap intervals and the random-set comparisons carry sampling error.

**Hosted Windows runner:** WINDOWS-CI-5.32.md (after delivery). It covers:
* both launchers' quick trials;
* the lock (one launcher refused while the other runs).

**Untested on your hardware:**
* all of 5.30, 5.31 and 5.32;
* Stage A and the three-way test, which are what your PC is asked to run;
* the lock under Wine. There is no working PowerShell under Wine here, so the plan's "tested under Wine" was not done.
  The lock is tested on the hosted runner only (WINDOWS-CI-5.32.md).
