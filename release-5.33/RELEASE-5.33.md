# EightMax 5.33

5.33 succeeds 5.32 (build `a1b8c70b51535672`). It is one release with six steps:

1. your Stage A results, filed and recomputed;
2. the plan;
3. the chart pf-5.31-fs-v1 for six-max 25 bb;
4. whether it is shown first;
5. what it changes, in plain numbers;
6. a proposal for Stage B.

* **No program changes:** mwcli, the hosts and eqtime keep their 5.32 source. Only their build identifier differs.
* **The page:** six-max 25 bb gets a "Chart" row with "5.18" (the default) and "5.33 flop solves (experimental)". The new
  chart is in a new library, `web/lib_deeplib531.js`. Nothing else on the page changes.
* **Kept byte for byte:**
  * every existing chart library, and every chart model trains to the same bytes (rule F5, B0);
  * existing studies, fixtures, states and checkpoints, which load as before;
  * the Stage A and three-way kits of 5.32 and their launchers (your PC is running the three-way test).

The plan was written and committed (`3ca27c3`) before any chart was solved. Rules F1 to F6 are those of
`plan-5.32.json`, word for word. The plan has no amendment.

## Baseline

5.32 was rebuilt byte for byte (build `a1b8c70b51535672`). Every self-test passed. The regression suite result is in
`validation/5.33/baseline-5.32.txt` and VALIDATION-5.33.md, section 1.

## 1. Your Stage A results (rule F6)

The zip is filed byte for byte. Every F1 number was recomputed from the raw `num` and `den` of every solve:

* with the shipped tools, bit for bit;
* with an independent Python recomputation, to 2.0e-14, with every verdict the same.

The F6(b) checks pass. **6 of 7 pots pass F1.** UTG Raise 2, BB Call 1 fails: the lower bound of D2 is −0.50e-4. It
keeps the 5.18 estimate.

## 2–4. The chart pf-5.31-fs-v1, and why it is not shown first

| rule | result |
|---|---|
| F1 | 6 Stage A pots PASS (plus the benchmark pot, by item 11 of 5.32); 1 FAIL |
| F2 (twin charts) | **PASS**: d(C1, C2) 3.20 against 26.84 |
| F3 (exploitability) | **PASS**: R1 packed 0.00073 bb a hand (limit 0.0015) |
| F4 (ranges settled) | **NOT DECIDED**: R1 moved the ranges of all 7 corrected pots by 2.1 to 8.1 times the twin difference, so round 2 is called |
| F5 (nothing old changes) | B0 (VALIDATION-5.33.md) |
| F6 (your results recomputed) | **PASS** |

Round 2 would take about 7.8 hours here, over the plan's 6 hours. It ships as **`Run 5.33 round 2 on this PC.bat`**: 896
solves, about **4.4 hours on your PC (an estimate, 3 to 8)**, resumable. **Not shown first:** rule F4 is not decided.

The page states which pots use values from flop solves and which keep the estimate:

* flop solves: 7 pots, 37.4% of deals;
* the estimate: UTG Raise 2, BB Call 1 (3.6%), and the other pots that see a flop (5.6%).

## 5. What changed (reported, not deciding)

R1 beside the 5.18 chart:

* the SB opens far more often by raising: 9.6% → 38.5% raise, 60.2% → 46.9% limp, and 12.4% → 0.1% all-in;
* the BB defends much wider: against the BTN it folds 18.1% instead of 36.5%, and against the CO and HJ the fold falls by
  about 17 points;
* first-in raising moves by 0.2 to 1.7 points.

Almost every move is larger than the twin difference. These are round-1 numbers: F4 says the ranges have not settled.
Full tables are in CONVERGENCE-5.33.md.

## 6. Stage B (a proposal only)

| chart | pots | solves | estimate on your PC |
|---|---|---|---|
| six-max 40 bb | 8 (31.0% of deals) | 2,336 | about 11.7 hours |
| eight-max 25 bb | 8 (27.9%) | 2,336 | about 9.9 hours |
| eight-max 40 bb | 8 (24.4%) | 2,336 | about 10.8 hours |

These come from your Stage A seconds per solve. Whether 40 bb solves take longer than 25 bb solves has not been
measured. Nothing is built for Stage B.

## Launchers

* **`Run 5.11 to 5.33 validation.bat`** covers 5.11 onward. It **refuses to start** (exit 3, with the reason) while Stage
  A or the three-way test of 5.32, or round 2 of 5.33, runs on the PC, in any folder.
* **`Run 5.33 round 2 on this PC.bat`**:
  * refused while a 5.32 long launcher runs, in any folder;
  * shares the lock of the 5.32 launchers in its own folder.
* **`Allow EightMax programs in Defender.bat`**: unchanged from 5.24.
* **The 5.32 launchers** (Stage A, three-way test): shipped byte for byte.

## What has not been run

Nothing of 5.33 has run on your PC. The hosted Windows runner's result is in WINDOWS-CI-5.33.md. Neither round 2 nor
rule F4 has been decided.
