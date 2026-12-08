# EightMax 5.32: final report

Build `a1b8c70b51535672`, version 5.32, on branch `ccr-41954eea-d8hzru`. The rules came first. `plan-5.32.json` was
committed (`cae806b`) before anything was measured or fitted, and it has no amendment. No chart is built or shown first:
library 5.18 stays first. No percentage of GTO is stated.

## Baseline

5.31 rebuilt byte for byte from the delivered archive (build `bdf1064554ad8e33`, 5 of 5 artifacts). Self-tests 17 of 17
exited 0. Regression: 956 tests, 953 passed, 0 failed, 3 skipped (root permissions, OpenCL, no PowerShell). Those are the
totals of 5.31's own run; nothing was run again.

## What was decided

| Part | Rule (written before) | Result |
|---|---|---|
| 1: the set | flopset-5.32-v1: k-medoids inside texture × high-card-group strata (A, K, QJ, T9); each stratum keeps its weight share exactly; 64 flops; two disjoint sets from the same two pools; none of the 164 reference flops | **built**: 15 strata a set (monotone K-high merged into monotone A-high by the plan's rule; it got no flop) |
| 1: item 10 | P10, S10 | P10 **PASS**; S10 **NOT MET** at any size (K* = 64) |
| 1: item 11 | P11, V11, A11 | **PASS** (all three) |
| 1: D532 | replaces flopset-5.31-v1 only if (1) item 11 passes, (2) E < 1.114 and < 1.080 set by set, (3) mean generality E lower for each set | **flopset-5.32-v1 replaces flopset-5.31-v1**: all three hold |
| 2 | the Stage A kit on the set D532 kept: 7 pots × 292 solves = 2,044; F1 to F6, the chance count, "fewer than three passing pots: stop" | **built and tried** (quick trials on Linux and under Wine); it runs on your PC |
| 3: shape | a or b by leave-one-pot-out error; b only if strictly lower | **b** (68.73 against 72.61, MSE × 1e4) |
| 3: P532 | with every value 0 the model reproduces 5.18 | **PASS**: 170 pots, 86,190 shares, 0 different |
| 3: H532 | 8 new pots: the corrected estimate nearer the solved shares than 5.18, bootstrap lower bound > 0, no role made worse | **not run yet**: it runs on your PC |

## Part 1: the numbers asked for

| At 64 flops | 5.32 set 1 / set 2 | 5.31 | 5.30 |
|---|---|---|---|
| exact E at the benchmark pot (points) | **0.656 / 0.620** | 1.114 / 1.080 | 1.263 / 1.350 |
| mean exact E over the 8 generality pots | **0.694 / 0.614** | 1.239 / 1.320 | |
| **ace-high weight** (all flops: 21.7%) | **22.7% / 22.7%** | 32.8% / 33.9% | 35.3% / 34.5% |
| **UTG against SB** (exact E) | **0.729 / 0.565** | 1.990 / 2.592 | 2.277 / 2.020 |
| **correlation of the two sets' errors** (exact) | **0.17** | 0.83 | 0.92 |
| MSE against the 164-flop reference, solved (estimate: 28.45) | 10.66 / 11.11 | 9.70 / 9.92 | 13.73 / 12.56 |
| V11: D [95% bootstrap] | 17.79 [5.11, 30.72] / 17.34 [3.31, 31.24] | | |
| A11: set against set, and each against the estimate | 6.90 against 32.97 and 37.27 | | |

On the solved values, the correlation of the two sets' errors (rough split) is −0.02. The correlation of the solved
set values with the reference is 0.680 (5.31: 0.795).

Generality, exact E per pot, 5.32 against 5.31 (set 1 / set 2):

| Pot | 5.32 | 5.31 |
|---|---|---|
| SB Limp, BB Check | 0.840 / 0.711 | 0.646 / 0.608 (**5.32 worse**) |
| BTN vs BB (benchmark) | 0.656 / 0.620 | 1.114 / 1.080 |
| CO vs BB | 0.680 / 0.598 | 1.248 / 1.305 |
| HJ vs BB | 0.663 / 0.610 | 1.307 / 1.454 |
| UTG vs BB | 0.678 / 0.582 | 1.348 / 1.585 |
| SB Limp, BB Raise, SB Call | 0.652 / 0.639 | 1.094 / 0.993 |
| SB Raise, BB Call | 0.651 / 0.588 | 1.164 / 0.943 |
| UTG vs SB | 0.729 / 0.565 | 1.990 / 2.592 |

## Failures and what got worse, stated plainly

* **My first regression run of 5.32 failed 2 tests** (970 of 975 passed). Eight older tests check that the workflow
  names the current validation script, and I had not updated that line. I fixed the eight test files, built again
  and ran everything again: 0 failed. The failed run is kept in `validation/5.32/`.
* **The first hosted Windows run failed one check of the new validation section "5.32".** I had pushed that build
  (`810857084c610c67`, commit `69cdf5a`). The flop set was right; my PowerShell check was wrong. It did not allow for
  the merged stratum "monotone/AK" that the plan's rule makes. **Your `Run 5.11 to 5.32 validation.bat` would have
  exited 1 on it.** I fixed the check, built a third time (`a1b8c70b51535672`, the one delivered), ran everything
  again, and the hosted runner ran again (WINDOWS-CI-5.32.md). The PowerShell cannot run here. So this check, like
  every PowerShell part of 5.32, is tested only on the hosted runner.
* **S10 is still not met** at any size, for the third release running.
* **The solved values at the benchmark pot are slightly farther from the reference than with 5.31's set:** MSE 10.66
  and 11.11 against 9.70 and 9.92. The V11 lower bounds are lower (5.11 and 3.31 against 9.08 and 9.57). D532 is
  decided on exact E and passes.
* **SB Limp, BB Check is worse than with 5.31's set** (0.84 / 0.71 against 0.65 / 0.61). It is the only generality pot
  that got worse, and it is pot 1 of Stage A.
* **The largest single class error in set 1 is larger:** 4.28 points (BB 92s) against 3.16.
* **Below 32 flops, the new strata do worse** than both earlier sets.
* **The lock was not tested under Wine,** though the plan says "tested under Wine and on the hosted runner". Wine here
  has no working PowerShell. The lock is tested only on the hosted runner (WINDOWS-CI-5.32.md).
* **The plan's "about 32%" of deals for the Stage A pots is wrong.** The 7 pots hold 26.9%; 32.4% counts the benchmark
  pot. The order of the launchers does not depend on it.
* **The plan's reason "the longer run" for running Stage A first is wrong.** It came from the 10 to 19 hours of
  EXTENSION-PROPOSAL-5.30.md. Measured here, Stage A is the shorter run (about 8.5 hours against about 16). The order
  stands on the plan's other reasons.
* **The engine values only the first seat** of a three-way flop. "All three seats' measured shares" is met as the role
  seat per hand plus the other two as a sum (CONVERGENCE-5.32.md, part 3).

## Part 2: Stage A, "Run 5.32 Stage A on this PC.bat"

* 7 unsolved heads-up pots of six-max 25 bb, most frequent first. Each is solved on the 64 + 64 flops of
  flopset-5.32-v1 and the 164 reference flops at its ranges: 292 solves, 2,044 in all.
* **Rules written first:** F1 (V11 and A11 per pot). At most 0.175 pots are expected to pass by chance; the chance of 3
  or more is at most 0.058 under any dependence. **Fewer than three passing pots: stop.** F2 to F5 are for later
  releases; F6 covers your PC.
* **The launcher:**
  * resumable;
  * at most 6 single-thread solves at a time, inside the thread limit;
  * one pot finished before the next;
  * times its first 6 solves and prints an estimate;
  * `-Quick`;
  * one results zip whenever it stops, with the raw num and den of every solve.
* **Quick trial:** Linux and Wine each took 10.6 min (0.97× the development machine's time). 6 of 6 solves were
  identical number for number to the development machine's. Resume and Ctrl+C were also tried. Hosted runner:
  WINDOWS-CI-5.32.md.
* **Runtime on your PC: an ESTIMATE of about 8.5 hours, between about 6 and 13 hours,** at the default 12 threads (6
  solves at a time). It comes from the development machine's times for the first 6 solves of each pot; it was not
  measured on your PC. Pot 1 (SB Limp, BB Check) is about a third of it. Memory: about 0.75 GB a solve, up to about
  4.5 GB.
* **Send back:** `EightMax-5.32-stageA-results.zip` (in the release folder) and the exit status.
* Not built, as asked: pf-5.31-fs-v1 and any chart.

## Part 3: the three-way correction pf-5.32-3r-v1, "Run 5.32 three-way test on this PC.bat"

* **The model:** a new identifier; pf-5.29-3w-v1 is unchanged.
  * One value per role: the SB cold-caller, and the BB behind an in-position caller.
  * The share taken from the role seat goes to the other two seats in proportion to their estimated range means, so the
    three shares add up as before.
  * Roles that were not measured get no correction.
  * At 0 it reproduces 5.18 bit for bit (P532: every one of 86,190 shares at 170 pots equal as a number, `Object.is`).
* **Fitted on your 5.29 results** (8 pots, 256 flops; shape b). Values in points taken from the role seat:
  * SB 25 bb +7.27;
  * SB 40 bb +4.35;
  * BB 25 bb −4.57;
  * BB 40 bb +1.09, not distinguishable from 0.

  On the fit pots the role bias falls from −8.86…+5.04 to −1.59…+1.86. Those pots were seen, so this is not evidence.
  Pot 8 gets slightly worse.
* **The test:** 8 new pots (all four charts, both roles, both depths, the most frequent of each, none of the eight) on
  32 new flops, 256 solves at 100 million deals. Rule H532.
* **Quick trial** with the 5.32 mwcli on Linux and under Wine: exit 0, P532 PASS, P29 identical, NO VERDICT. Linux and
  Wine were identical number for number.
* **Runtime on your PC: an ESTIMATE of about 16 hours, between about 14 and 21 hours,** at 12 threads. Your 5.29 run of
  the same size took 15.9 hours; these pots are not measured. Memory up to about 6 GB; disk up to about 4 GB.
* **Fewer deals or flops?**
  * **50 million deals: probably the same decision, but not proven.** It would take about 8 to 10 hours. Refitting your
    5.29 data at 50 million chose the same shape, with values within 0.2 points. But H532's convergence check would
    then compare against 25 million, which was never measured.
  * **16 flops: no.** The SB 25 bb value moves from 7.27 to 4.69.
  * The launcher runs the plan's budget (32 flops, 100 million deals).
* **Send back:** `EightMax-5.32-threeway-results.zip` (in the release folder) and the exit status.

**The two launchers refuse to run at the same time** (exit 3, nothing touched). **Run Stage A first.** It is the shorter
of the two, but its runtime estimate is less certain (not measured on your PC), and its stop rule decides a whole line
of work.

## Part 4: status only (nothing changed)

* **The BB chip shown disabled in the First in row, with "BB wins if everyone folds":** done, in 5.25.
* **The test that the BB's range appears after the SB raises:** done, in 5.25.
* **The rake factor for limped pots: not done.** The 5.27 measurement was unresolved (2.561 [2.458, 2.686], all 16
  solves stopped at the iteration limit). cash-5.28-pt-v1 keeps the table value 2.4.

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* 5.31 rebuilt byte for byte; 5.32 built twice more, byte for byte (9 of 9 artifacts identical).
* The stored equities recompute bit for bit (spot checks) and average to the preflop tables (P10). Every exact E, M and
  correlation is exact, with no sampling.
* Rebuilt from the stored equities, the code gives the shipped flop set and the item 10 report bit for bit.
* P11 and the 18 flops shared with 5.31 reproduce the stored solves number for number.
* D532 recomputes from the stored reports.
* pf-5.32-3r-v1 at 0 is the 5.18 estimate (P532). The fit recomputes from your 5.29 zip to the shipped values.
* Nothing that existed changed: B0 (a) to (m), all exit 0. The engine, hosts, mwcli, eqtime and page have no source
  change. Every chart model trains to the 5.31 bytes. Every chart library, flopset-5.30-v1, flopset-5.31-v1, their
  tools and the 5.29 kit keep their bytes.

**Tested on the development machine (Linux, 4 processors) and under Wine:**
* Part 1, the fit, the test-pot rule and the flop draw.
* Both PC runners' quick trials, Stage A's resume and its Ctrl+C.
* The regression suite: 975 tests, 972 passed, 0 failed, 3 skipped (each with its reason).
* Self-tests 17 of 17.
* The packaged archive under Wine.

The bootstrap intervals, random-set comparisons and held-out comparisons carry sampling error.

**Hosted Windows runner:** WINDOWS-CI-5.32.md, written after delivery. It covers the validation launcher, both quick
trials and the lock.

**Untested on your hardware:**
* all of 5.30, 5.31 and 5.32;
* Stage A and the three-way test, which are what your PC is asked to run;
* the lock, anywhere but the hosted runner.

**Untested anywhere:** any chart from flopset-5.32-v1 or pf-5.32-3r-v1; eight-max and 40 bb heads-up pots on the
set; the correction on pots it was not fitted on (that is H532).

## For you, in order

1. **(If Defender blocks a program)** `Allow EightMax programs in Defender.bat`.
2. **`Run 5.11 to 5.32 validation.bat`** (about 75 to 200 minutes). Send back `EightMax-5.32-results.zip` and the
   exit status.
3. **`Run 5.32 Stage A on this PC.bat`, FIRST of the two long runs.** ESTIMATE about 8.5 hours (6 to 13). It can be
   closed and restarted. Send back `EightMax-5.32-stageA-results.zip` and the exit status.
4. **`Run 5.32 three-way test on this PC.bat`, after Stage A has finished.** ESTIMATE about 16 hours (14 to 21). Send
   back `EightMax-5.32-threeway-results.zip` and the exit status.
5. Your 5.31 validation results (`EightMax-5.31-results.zip`), when you have them. They will be filed byte for byte in
   `release-5.31/pc-results/`.
