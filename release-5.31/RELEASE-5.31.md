# EightMax 5.31

5.31 succeeds 5.30 (build `87b7251e9c99653f`). It is Stage 0 of EXTENSION-PROPOSAL-5.30.md: a stratified flop set,
measured under the rules of 5.30.

* **No program changes:** mwcli, the hosts and eqtime keep their 5.30 source (and so their 5.29 source). Only their build
  identifier differs.
* **No interface change:** the page is built from the 5.30 web sources, byte for byte. No chart, chart model or library is
  added. The 5.18 preflop charts stay first.
* **Saved files keep their bytes and their trainer:** existing studies, fixtures, states, checkpoints and chart
  libraries. Nothing old is refused.
* **Kept byte for byte:** flopset-5.30-v1, `tools/pf530.js` and the 5.29 three-way kit, which is running on your PC.
* **What is new:** a stratified fixed flop set, `flopset-5.31-v1`, and its measurement.

The rules were written before anything was measured (`plan-5.31.json`, in this folder and in `release-5.31/`). The plan
has no amendment.

## 1. The stratified flop set (flopset-5.31-v1)

* **Why:** flopset-5.30-v1 held no paired flop at any size (paired flops are 17% of all flops), put too much weight on
  ace-high flops, and its two sets shared their error (correlation 0.92 on exact equity).
* **The method:** the k-medoids of 5.30, run inside four texture strata: paired, monotone, two-tone and rainbow.
  * Each stratum keeps its share of the weight exactly.
  * Each stratum gets its share of the flops: 11, 3, 30 and 20 of 64.
  * Two disjoint sets from the same two pools as 5.30. Neither holds any of the 164 reference flops of 5.26.

## 2. Item 10 again: exact equity, no solving

* **The inputs:** the exact flop equities of 5.30, after a spot check: 20 flop classes recomputed bit for bit.
* **P10: PASS** (1.97e-6).
* **S10: NOT MET** at any size, as in 5.30, so K* = 64.

| At 64 flops | 5.31 set 1 / set 2 | 5.30 set 1 / set 2 |
|---|---|---|
| E (mean error, points) | 1.114 / 1.080 | 1.263 / 1.350 |
| M (largest error, points) | 3.16 / 3.20 | 3.94 / 4.10 |
| paired flops | 11 / 11 | 0 / 0 |
| weight on ace-high flops (21.7% of all flops) | 32.8% / 33.9% | 35.3% / 34.5% |
| correlation of the two sets' errors | 0.83 | 0.92 |
| worst class | BB A3o / BTN AKo | BB A5o / BB A4o |

* At 48 and 64 flops the new sets are better than those of 5.30; at 16 to 32 flops they are worse.
* All sizes, the five worst classes and the composition are in CONVERGENCE-5.31.md.

## 3. Generality (exact equity, 8 pots; reported, not deciding)

* Set 1 is better than the 5.30 set 1 on all eight pots. Set 2 is better on six.
* UTG against the SB is still the worst pot: both sets are worse there than a typical random set.

## 4. Item 11 again: the six-max 25 bb benchmark on the new set: PASS

| Rule | 5.31 | 5.30 |
|---|---|---|
| P11: three reference flops solved again give the stored numbers | PASS (identical) | PASS |
| V11: each set nearer the 164-flop reference than the 5.18 estimate (MSE, points²; estimate 28.45) | PASS: 9.70 and 9.92; lower bounds 9.1 and 9.6 > 0 | PASS: 13.73 and 12.56 |
| A11: the two sets agree with each other more closely than either agrees with the estimate | PASS: 4.00 against 32.38 and 27.57 | PASS: 3.30 against 35.09 and 37.99 |

## 5. The decision (D531, fixed in the plan): flopset-5.31-v1 replaces flopset-5.30-v1

* (a) Item 4 passed.
* (b) Its exact E is below that of flopset-5.30-v1, set by set: 1.114 < 1.263 and 1.080 < 1.350.

Both hold, so any later work (Stage A) would use flopset-5.31-v1. Nothing in 5.31 uses either set for a chart.

## 6. The proposal: unchanged

K* is still 64, and the new set solved in 90.7 s on average, inside the 86 to 131 s of 5.30. So the proposal's solve
counts and runtime stand: about 2,000 flop solves, 10 to 19 hours on your PC (estimated, not measured there). Stage A
is not started.

## Files

New:
* `tools/pf531.js`, `tools/kit531/flopset.json`, `tools/validate_windows531.ps1`;
* `tests/v531.test.js`;
* "Run 5.11 to 5.31 validation.bat" and `launchers/make_script531.py`;
* `validation/5.31/`.

Changed:
* `kit523/common.ps1` and `kit525/common.ps1` (accept 5.31);
* the version lists of the tests;
* `.github/workflows/windows.yml` (release tree).

Details are in BUILD-5.31.md. No percentage of GTO is stated.
