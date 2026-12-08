# EightMax 5.32

5.32 succeeds 5.31 (build `bdf1064554ad8e33`). It has four parts:
1. a flop set stratified by high card as well;
2. the Stage A kit for your PC;
3. a three-way correction with one value per role, and its test kit for your PC;
4. a status report.

* **No program changes:** mwcli, the hosts and eqtime keep their 5.31 source. Only their build identifier differs.
* **No interface change:** the page is built from the 5.31 web sources, byte for byte. No chart is built or shown first.
  Library 5.18 stays first.
* **Saved files keep their bytes and their trainer:** existing studies, fixtures, states, checkpoints and chart
  libraries. Nothing old is refused.
* **Kept byte for byte:**
  * every chart model and library;
  * flopset-5.30-v1 and flopset-5.31-v1 with their tools;
  * the 5.29 kit.

The rules were written before anything was measured or fitted (`plan-5.32.json`, commit `cae806b`). The plan has no
amendment.

## Baseline

5.31 rebuilt byte for byte (5 of 5 artifacts, build `bdf1064554ad8e33`). Self-tests: 17 of 17. Regression: 956 tests,
953 passed, 0 failed, 3 skipped, each with its reason (`validation/5.32/baseline-5.31.txt`).

## 1. flopset-5.32-v1: the flop set by texture and high card

* **The method:** the k-medoids of 5.30, run inside texture strata (paired, monotone, two-tone, rainbow) by high-card
  group (A, K, QJ, T9).
  * Each stratum keeps its weight share exactly.
  * A group with no flop is merged with its lighter neighbour: at 64 flops, monotone K-high joins monotone A-high.
  * 64 flops; two disjoint sets from the same two pools; none of the 164 reference flops.

| At 64 flops | 5.32 set 1 / set 2 | 5.31 | 5.30 |
|---|---|---|---|
| E at the benchmark pot (exact, points) | **0.656 / 0.620** | 1.114 / 1.080 | 1.263 / 1.350 |
| M (largest class error, points) | 4.28 / 2.61 | 3.16 / 3.20 | 3.94 / 4.10 |
| weight on ace-high flops (21.7% of all flops) | **22.7% / 22.7%** | 32.8% / 33.9% | 35.3% / 34.5% |
| correlation of the two sets' errors | **0.17** | 0.83 | 0.92 |
| mean E over the 8 generality pots | **0.694 / 0.614** | 1.239 / 1.320 | |
| UTG against SB (generality) | **0.729 / 0.565** | 1.990 / 2.592 | 2.277 / 2.020 |
| item 11 (V11, A11) | PASS | PASS | PASS |
| MSE against the 164-flop reference (points²; estimate 28.45) | 10.66 / 11.11 | 9.70 / 9.92 | 13.73 / 12.56 |

* **S10 is still NOT MET** at any size.
* **Worse than 5.31:**
  * SB Limp, BB Check (0.84 / 0.71 against 0.65 / 0.61);
  * the largest single class error of set 1;
  * the solved MSE at the benchmark pot (about 1 point² higher);
  * every size below 32 flops.

**Decision D532 (fixed in the plan): flopset-5.32-v1 replaces flopset-5.31-v1.** All three conditions hold:
1. item 11 passes;
2. E 0.656 < 1.114 and 0.620 < 1.080;
3. mean generality E 0.694 < 1.239 and 0.614 < 1.320.

## 2. Stage A for your PC: "Run 5.32 Stage A on this PC.bat"

* **What it runs:**
  * the 7 unsolved heads-up pots of six-max 25 bb, most frequent first;
  * each on the 64 + 64 flops of flopset-5.32-v1 and the 164 reference flops at that pot's ranges;
  * 292 solves a pot, 2,044 in all.
* **Rules written first:**
  * F1 (V11 and A11 per pot);
  * the chance count (at most 0.175 passing pots expected by chance);
  * the stop rule: fewer than three passing pots, stop;
  * F2 to F6 for later releases.
* **The launcher:**
  * resumable;
  * at most 6 solves at a time, inside the thread limit;
  * one pot finished before the next;
  * times its first 6 solves and prints an estimate;
  * a quick trial;
  * one results zip whenever it stops, with the raw num and den of every solve.
* **Runtime on your PC: an ESTIMATE of about 8.5 hours, between about 6 and 13 hours.** It is not measured there.
* **Send back:** `EightMax-5.32-stageA-results.zip`.
* **Not built:** pf-5.31-fs-v1 and any chart.

## 3. The three-way correction pf-5.32-3r-v1 and its test

* **Data:** your filed 5.29 results (8 pots, 256 flops). C7 was NOT CONSISTENT: SB-caller pots −6.14, in-position-caller
  pots +2.06 points.
* **The model:**
  * a new identifier; pf-5.29-3w-v1 is unchanged;
  * one value per role (the SB cold-caller; the BB behind an in-position caller);
  * the share taken from the role seat goes to the other two seats in proportion to their estimated range means, so
    the three shares add up as before;
  * roles that were not measured get no correction;
  * with every value 0 it is the 5.18 estimate (P532: 170 pots, 86,190 shares, 0 different).
* **Shape:** b, per role and depth, chosen by leave-one-pot-out error under the rule written first (68.73 against
  72.61). Values, in points taken from the role seat:
  * SB 25 bb +7.27;
  * SB 40 bb +4.35;
  * BB 25 bb −4.57;
  * BB 40 bb +1.09, not distinguishable from 0.
* **The test, "Run 5.32 three-way test on this PC.bat":**
  * 8 new pots (all four charts, both roles, both depths, none of the eight), 32 new flops;
  * rule H532: the corrected estimate nearer the solved shares than the 5.18 estimate, with a bootstrap lower bound
    above 0, and no role made worse.
  * **Runtime: an ESTIMATE of about 16 hours, between about 14 and 21 hours** (your 5.29 run of the same size took 15.9).
* **Fewer deals or flops:**
  * 50 million deals would probably decide the same way, but its convergence check was never measured;
  * 16 flops would not.
* **Send back:** `EightMax-5.32-threeway-results.zip`.
* **The two launchers refuse to run at the same time. Run Stage A first.**
* **Where it lives:** a tool-level value model. The trainer keeps its bytes, so no chart uses it in 5.32.

## 4. Status only (nothing changed)

* **The BB chip shown disabled in the First in row, with "BB wins if everyone folds":** done in 5.25.
* **The test that the BB's range appears after the SB raises:** done in 5.25.
* **The rake factor for limped pots: not done.** The 5.27 measurement was unresolved; cash-5.28-pt-v1 keeps the table
  value 2.4.

## Files

New:
* tools:
  * `tools/pf532.js`, `tools/kit532/flopset.json`;
  * `tools/pf532a.js`, `tools/pc532a.js`, `tools/kit532a/`;
  * `tools/pf532t.js`, `tools/pc532t.js`, `tools/kit532t/`, `tools/pclock532.ps1`;
  * `tools/validate_windows532.ps1`;
* `tests/v532.test.js`;
* launchers:
  * "Run 5.11 to 5.32 validation.bat" (with `launchers/make_script532.py`);
  * "Run 5.32 Stage A on this PC.bat";
  * "Run 5.32 three-way test on this PC.bat";
* `validation/5.32/`.

Changed:
* `kit523/common.ps1` and `kit525/common.ps1` (accept 5.32);
* the version lists of the tests;
* `.github/workflows/windows.yml` (release tree).

Details are in CONVERGENCE-5.32.md and BUILD-5.32.md. No percentage of GTO is stated.
