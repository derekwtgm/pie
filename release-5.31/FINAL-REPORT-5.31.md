# EightMax 5.31: final report

Build `bdf1064554ad8e33`, version 5.31, on branch `ccr-41954eea-d8hzru`. The rules came first. `plan-5.31.json` was committed
(`429ea28`) before any equity was read or computed and before any flop was solved, and it has no amendment. 5.31 is
Stage 0 of EXTENSION-PROPOSAL-5.30.md and nothing else. No percentage of GTO is stated.

## What was decided

| Item | Rule | Result |
|---|---|---|
| Baseline | rebuild 5.30, its regression and every self-test | rebuilt byte for byte (build `87b7251e9c99653f`, 5 of 5 artifacts); self-tests 17 of 17 exited 0; regression 939 tests, 936 passed, 0 failed, 3 skipped (each with its reason) |
| Inputs | the stored exact equities of 5.30 are used only if 20 flop classes recompute bit for bit | **PASS** for both files, 0 numbers different |
| 1 | build flopset-5.31-v1: the 5.30 k-medoids inside the paired, monotone, two-tone and rainbow strata | **built**: two disjoint sets of 64 flops, 11 / 3 / 30 / 20 by stratum, each stratum at its exact share of the weight, none of the 164 reference flops |
| 2: P10 | the exact all-flop equity equals the preflop tables | **PASS** (1.97e-6) |
| 2: S10 | the smallest K at which both sets have E ≤ 0.25 and M ≤ 1.0 point | **NOT MET** at any size; K* = 64. At 64: E 1.114 and 1.080 (5.30: 1.263 and 1.350) |
| 3 | generality, 8 pots, exact equity (reported) | set 1 lower than 5.30's set 1 on all 8 pots; set 2 lower on 6 of 8 |
| 4: P11 | three reference flops solved again give the stored numbers | **PASS**, identical |
| 4: V11 | both sets nearer the 164-flop reference than the 5.18 estimate, bootstrap lower bounds > 0 | **PASS**: MSE 9.70 and 9.92 against 28.45 points² (5.30: 13.73 and 12.56) |
| 4: A11 | the two sets agree with each other more closely than either agrees with the estimate | **PASS**: 4.00 against 32.38 and 27.57 |
| 4 | PASS if V11 and A11 both pass | **PASS** |
| 5: D531 | flopset-5.31-v1 replaces flopset-5.30-v1 if item 4 passes and its exact E is below 1.263 and 1.350, set by set | **flopset-5.31-v1 replaces flopset-5.30-v1** for later work |
| 6 | update the proposal's counts and runtime only if K* ≠ 64 or the mean solve time is outside 86 to 131 s | **unchanged**: K* = 64, mean 90.7 s. The proposal stands; Stage A is not started |

## Item 5, the decision, in one paragraph

**flopset-5.31-v1 replaces flopset-5.30-v1 for later work.** Both parts of the rule written before measuring hold:
* item 4 passed (P11, V11 and A11);
* the exact E of each new set is below that of the 5.30 set from the same pool: 1.114 < 1.263 and 1.080 < 1.350.

"Later work" means the set any Stage A would use. Nothing in 5.31 uses either set for a chart, and flopset-5.30-v1
keeps its bytes.

## What this means

* **The two named faults of 5.30, one each:**
  * **paired flops: fixed.** Every set now holds 11 paired flops (17.2% of the weight, their true share), and 3
    monotone flops (5.2%). flopset-5.30-v1 held neither kind.
  * **ace-high weight: reduced, not fixed.** 32.8% and 33.9% of the weight at 64, against 35.3% and 34.5% in 5.30 and
    21.7% of all flops. The strata are textures, not high cards. Offsuit aces still come out worst on exact
    equity (A3o in set 1, AKo in set 2), by less than before (largest error 3.2 points, against 4.1).
* **The shared error: smaller, still large on exact equity.** The two sets' errors correlate at 0.83 (5.30: 0.92).
  On the solved values the rough split of 5.30 says the sets now share little of their error. That split rests on
  unproven assumptions and on a difference of two noisy numbers: it supports the direction, not the size.
* **On the benchmark pot, the new set is better on every measure item 11 uses:** nearer the reference (MSE 9.7 and 9.9
  against 13.7 and 12.6), and nearer held-out random flops in 5 of 6 comparisons.
* **What did not improve:**
  * S10 is still not met at any size.
  * Below 48 flops the stratified sets are worse than those of 5.30 on exact equity.
  * UTG against the SB is still the worst pot. Both sets are worse there than a typical random set of 64 flops, and set
    2 is worse there than either 5.30 set.
* **One suggestion from the numbers, not tested:** the 5.19 subset of 64 flops, stratified by texture and high card,
  scores E 0.875 on the same measure. It is not eligible (it holds 8 reference flops). Stratifying by high card as well
  might remove the ace-high excess. Nothing of that is built or measured.

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* The stored equities of 5.30 recompute bit for bit (spot check) and average to the preflop tables (P10).
* The stratified code:
  * as one stratum, it is the 5.30 k-medoids bit for bit;
  * within each stratum of the shipped sets, no single swap helps;
  * rebuilt from the stored equities, it gives the shipped set and the item 2 report bit for bit.
* Every E, M and correlation on exact equity is exact, with no sampling.
* P11, and the 23 flops shared with 5.30, reproduce the stored solves number for number.
* Item 4, the diagnostic and D531 recompute from the stored solves (regression suite).
* Nothing that existed changed (B0, VALIDATION-5.31.md):
  * the engine, the hosts, mwcli, eqtime and the page have no source change;
  * every chart model trains to the 5.30 bytes;
  * every chart library, flopset-5.30-v1, `tools/pf530.js` and the 5.29 kit keep their bytes.

**Tested on the development machine (Linux, 4 processors):** items 1 to 4 and the diagnostics. The bootstrap
intervals, random-set and held-out comparisons carry sampling error.

**Tested under Wine:** the delivered archive and its validation launcher (packaging). **Hosted Windows runner:**
WINDOWS-CI-5.31.md, after delivery.

**Untested on your hardware:**
* all of 5.30 and 5.31;
* the 5.29 three-way measurement, which is running on your PC now.

**Untested anywhere:**
* fixed-set values on any pot but the benchmark (the generality check is exact equity, not solved values);
* eight-max, other stacks and three-way pots;
* any chart built from either set.

## For you

* **Step 1:** when the 5.29 three-way check has finished, or while it is stopped, run
  `Run 5.11 to 5.31 validation.bat`. It covers 5.11 to 5.31, so it stands in for the 5.30 launcher too. Send back
  `EightMax-5.31-results.zip` and its exit status.
* **Still open:** `EightMax-5.29-pc-results.zip` from the three-way check you are running. Its kit is shipped byte for
  byte.
* **Your decision on Stage A:** EXTENSION-PROPOSAL-5.30.md stands, with flopset-5.31-v1 as its set by D531. It would be
  a resumable PC launcher of about 2,000 flop solves, 10 to 19 hours, not measured on your PC. Nothing of it is built
  until you say so.
