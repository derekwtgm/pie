# EightMax 5.29 items 7 to 9: the three-way check from your PC, checked against its own rules

**Verdict: C7 NOT CONSISTENT.** By the rule of `plan-5.29.json`, written before measuring:
* no correction is fitted: item 8 stops, and F8 and H8 are not run;
* no library 5.29 is built;
* **S9: library 5.18 stays first**, as it already is in every release up to 5.31.

The report states, as the plan requires: *SB three-way calls in the 5.18 charts are too wide (the estimate gives the small
blind more of a three-way pot than the solves do).*

## The input

* **File:** `EightMax-5.29-pc-results.zip` (SHA-256 `2b9ba4ba9f6320f31960fbfd90fadfadea521cdaf02403854dd69d5e8b0ec5eb`,
  1,295 files). It is kept byte for byte in `pc-results/`.
* **What produced it:** `Run 5.29 three-way check on this PC.bat`, using `mwcli.exe` of the 5.29 folder, on your PC.
* **Thread limit:** 12, so 6 flop solves at a time with 2 threads each.
* **Time:** 2026-12-07 13:00 to 2026-12-08 04:52 (your clock).
  * Solving took 949.7 minutes (15.8 hours) for 256 of 256 flops. The kit's estimate was 10.0 to 20.1 hours.
  * A flop took 22.2 minutes on average (13.1 to 26.7).
  * The largest peak memory of one solve process was 1,074 MiB.

## What was checked on the development machine

| Check | Result |
|---|---|
| `flops.json` is the kit's `tools/kit529/flops.json` | identical |
| each pot's key, text and set (fit or held-out) are those of the plan | 8 of 8 |
| each pot solved its own flop set: draws 1 to 32 (F) for pots 1, 4, 6 and 7; draws 33 to 64 (H) for pots 2, 3, 5 and 8 | 8 of 8; F and H share no flop |
| every flop of every pot has its full and its half result | 256 full and 256 half |
| the budget of amendment 1: 100,000,000 deals for a full result and 50,000,000 for a half, 32 deals an update | 512 of 512 files |
| `tools/pf529.js report` of 5.29 (byte for byte the same file in 5.31), run again on a copy of your raw files | `summary.txt` **byte-identical**. `three-report-5.29.json` is identical except the four P29 chart solve times, which are wall clock (`pc-results/three-report-5.29-recheck.json`) |

## Item 7: the range-mean bias of the first seat to act after the flop

Points of the pot; negative means the 5.18 estimate is too high. The intervals are bootstrap 95% intervals over the 32
flops. "50M vs 100M" is the convergence measure; the rule is below 1 point.

| Pot | Set | Chart | Caller (first to act) | Solved | Estimate | Bias B_p [95%] | 50M vs 100M |
|---|---|---|---|---:|---:|---|---:|
| 1: CO Raise 2, SB Call 1.5, BB Call 1 | fit | 6-max 25 bb | SB (SB) | 22.06 | 30.92 | **−8.86** [−12.52, −4.94] | 0.13 |
| 2: UTG Raise 2, BTN Call 2, BB Call 1 | held-out | 6-max 25 bb | in position (BB) | 23.27 | 18.23 | **+5.04** [1.85, 8.90] | 0.08 |
| 3: HJ Raise 2.2, SB Call 1.7, BB Call 1.2 | held-out | 6-max 40 bb | SB (SB) | 26.29 | 31.36 | **−5.07** [−7.75, −1.55] | 0.23 |
| 4: UTG Raise 2.2, BTN Call 2.2, BB Call 1.2 | fit | 6-max 40 bb | in position (BB) | 23.16 | 24.54 | −1.38 [−3.71, 1.36] | 0.15 |
| 5: MP Raise 2, SB Call 1.5, BB Call 1 | held-out | 8-max 25 bb | SB (SB) | 24.99 | 30.80 | **−5.82** [−9.45, −1.24] | 0.13 |
| 6: MP Raise 2, BTN Call 2, BB Call 1 | fit | 8-max 25 bb | in position (BB) | 21.71 | 17.90 | **+3.81** [1.17, 6.97] | 0.09 |
| 7: HJ Raise 2.2, SB Call 1.7, BB Call 1.2 | fit | 8-max 40 bb | SB (SB) | 26.29 | 31.09 | **−4.81** [−7.47, −1.45] | 0.23 |
| 8: HJ Raise 2.2, BTN Call 2.2, BB Call 1.2 | held-out | 8-max 40 bb | in position (BB) | 25.21 | 24.43 | +0.78 [−1.98, 4.18] | 0.14 |

**C7, condition by condition** (CONSISTENT only if all four hold):

| Condition | Result |
|---|---|
| (a) at least 7 of the 8 pots converged | **holds**: 8 of 8 (0.08 to 0.23 points) |
| (b) the pooled bias has a 95% interval that excludes 0 | **holds**: −2.04 [−3.17, −0.47] |
| (c) at least 7 converged pots have the sign of the pooled bias | **fails**: 5 of 8 are negative, 3 are positive |
| (d) no converged pot has an interval entirely on the other side of 0 | **fails**: pots 2 and 6 lie entirely above 0 |

**Reported beside, not deciding:**
* the four SB-caller pots pooled: **−6.14 [−8.16, −3.51]**;
* the four in-position-caller pots pooled: **+2.06 [0.49, 4.34]**;
* the 5.26 pot (HJ open, SB call, BB call, six-max 25 bb, 24 flops, your PC): the small blind's mean share was 0.309
  estimated against 0.233 solved. That is 5.26's own aggregation, with no interval (PC-RESULTS-CHECK-5.28.md).

**P29** (the precondition of item 8): **PASS**.
* (a) largest difference 0 over 170 pots;
* (b) 3.8e-15 over 214 pots;
* (c) the four charts at first3 = 0 rebuild the shipped 5.18 data strings, identical.

The model is sound at λ = 0; the fit is not run only because C7 failed.

## What this means

**Measured, on your PC, on these eight pots:** the 5.18 estimate is wrong in opposite directions, depending on who
called.
* **When the small blind calls:** it gives the small blind too much of the pot, 4.8 to 8.9 points on the four pots,
  every interval below 0. The 5.26 pot points the same way.
* **When a player in position calls:** it gives the big blind, who then acts first, too little. Pots 2 and 6 are above
  0; pots 4 and 8 are not distinguishable from 0.

**A reading, not tested:** pf-5.29-3w-v1 has one correction, which moves the first seat to act in one direction in
every pot. It cannot fit errors of opposite sign, and the rule written before measuring refused to fit it.

**What changes:** nothing in the program.
* The 5.18 charts stay first.
* pf-5.29-3w-v1 stays in the page as a model with no library, as shipped.
* Nothing is built from these values.

**Untested** (plan-5.29.json item 8):
* the values of the seats that act second and last;
* stacks other than 25 and 40 bb;
* four-way pots;
* ICM;
* exact cards (Ranked hand groups were used).

No percentage of GTO is stated.
