# EightMax 5.26

5.26 succeeds 5.25 (build `4479fa8a974291e7`). It is Phase 9: preflop charts from flop solves. There is **no change
to training**:

* The engine, the desktop host, mwcli, eqtime and every format keep their 5.25 source byte for byte (B0,
  VALIDATION-5.26.md).
* The chart model gains one read-only function.
* The chart libraries keep their bytes: **the 5.18 charts stay first**.
* Existing studies, fixtures, states and checkpoints keep their bytes and their trainer.

The rules of every comparison were written before it ran (`plan-5.26.json`, in this folder, in `source/tools` and in
`release-5.26/`). Amendment 1 was committed before the run it governs. Amendment 2 was committed after a one-flop
pipeline check, and says so. The measurements are in CONVERGENCE-5.26.md.

## 1. A fit of the estimate per pot (item 7): fit-5.26-v1

`source/tools/pf526.js` fits 12 numbers per heads-up pot to the flop solves of that pot:

* the slope on the equity logit;
* a position shift that keeps the pot zero-sum;
* the leverage;
* the nine playability weights.

The fit is weighted least squares over every hand class of both players. At the 5.18 parameters it is the 5.18
estimate exactly, which the regression suite checks at every heads-up pot of a chart. A fitted pot enters the
unchanged chart model pf-5.19-v1 through its "solved" correction table.

The flops are 164 well-spread flops drawn by weight, with a fixed seed: fit A (50), fit B (50, an independent second
fit) and a held-out set (64).

## 2. The benchmark (item 8): it fails

Six-max, 25 bb, 0.1 bb ante; BTN opens to 2 bb and BB calls. On the 64 held-out flops:

| values | mean absolute difference from the solves (points of the pot) |
|---|---|
| 5.18 estimate | 4.35 |
| fit A | 5.85 |
| fit B | 4.36 |

* **The values:** rule R8_1 needed both fits nearer than the estimate with 95% confidence. Fit A is farther and fit B
  is level, so the benchmark **fails**.
* **The ranges:** the largest S4 move from the 5.18 ranges is 1.73 points (fit A) and 6.92 points (fit B). The two
  fits differ from each other by 5.24, so the change is **not** larger than the fit-to-fit difference.
* **Why:** two independent sets of 32 random flops disagree with each other (5.7 points) more than the estimate
  disagrees with all 64 (4.35). This pot's values are still mostly flop noise at 50 to 64 flops.

## 3. The extension (item 9): not run

The plan extends the method to the common pots at 25 and 100 bb, six and eight seats, only if the benchmark passes.
It did not, so no other pot was fitted and no chart changed. The 5.18 chart stays first everywhere.

## 4. Three-way values against a solve (item 10): the verdict waits for your PC

* **The new function:** `estShare3` (`web/lib_deep.js`, read-only) gives the estimate's three-way chance of winning
  the main pot. It is the value the engine trains with (30 three-way pots, largest difference 1.6e-15).
* **The solve:** a three-way pot (six-max 25 bb; HJ opens, SB and BB call) is solved on 24 flops by the native
  multiway engine, with the Ranked grouping. Exact cards do not fit in 16 GB (amendment 1).
* **The comparison:** the solve's per-hand values for SB are compared with the estimate. The reference is the heads-up
  estimate's error on the same number of held-out flops (amendment 2).
* **On your PC:** `Run 5.26 preflop fit on this PC.bat` runs it: about 2 to 4 hours, resumable, three flops at a
  time. It needs Node.js 18 or later; otherwise it downloads the official Node.js 22.23.5, checked by SHA-256.

## 5. Windows validation

* **The script:** `validate_windows526.ps1` runs every section of 5.25 plus "5.26".
* **The checks of "5.26":** `estShare3` is in the page; the four chart libraries keep their bytes; the PC kit is
  complete; the plan and the reports are in the folder.
* **The launcher:** "Run 5.11 to 5.26 validation.bat" (`launchers/make_script526.py`).
* **The 5.25 kits:** the 5.23 and 5.25 measurement kits accept a 5.26 build.

No percentage of GTO is stated anywhere in this release.
