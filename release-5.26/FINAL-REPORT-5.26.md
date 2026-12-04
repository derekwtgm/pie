# EightMax 5.26: final report

5.26 is a new build (`e9f3f2b92495fd33`). It is Phase 9: preflop charts from flop solves. **No change to training.**

* The engine, the desktop host, mwcli, eqtime and every format keep their 5.25 source byte for byte.
* The chart model gains one read-only function (`estShare3`).
* New tools fit the estimate to flop solves (`tools/pf526.js`, method **fit-5.26-v1**).
* Your studies, fixtures, states and checkpoints keep their bytes and their trainer.
* **The charts shown first are the 5.18 charts, byte for byte.**

5.27 (cash repairs) starts when you say "continue".

## The four items, by the rules written before the runs (plan-5.26.json, two amendments)

| item | result |
|---|---|
| 7. Fit the estimate's parameters per pot | fit-5.26-v1: 12 numbers per pot, weighted least squares over every class; at the 5.18 parameters it is the 5.18 estimate (rule P0, largest difference 2e-16); 164 well-spread random flops (fit A 50, fit B 50, held out 64) |
| 8. Benchmark: six-max 25 bb, BTN open, BB call | **FAIL** (rule R8_1). On the 64 held-out flops fit A is farther from the solves than the 5.18 estimate (mean absolute 5.85 against 4.35 points of the pot), and fit B is level with it (4.36; interval of the gain [-11.2, 21.1] x 1e-4). The range change is **not** larger than the difference between the two independent fits (largest S4 move: E-A 1.73, E-B 6.92, A-B 5.24 points) |
| 9. Extension to the common pots at 25 and 100 bb, six and eight seats | **not run**: the plan runs it only if the benchmark passes. The 5.18 charts stay first |
| 10. Three-way values against a solve | method, tools and a one-flop pipeline check here; **the verdict waits for your PC** (24 flops, about 2 to 4 hours, `Run 5.26 preflop fit on this PC.bat`) |

What the benchmark shows (CONVERGENCE-5.26.md, section 2): two independent sets of 32 random flops disagree with each
other more than the estimate disagrees with 64 of them. At 50 to 64 flops a pot, this pot's values are still mostly
flop noise. Fitting 12 numbers instead of 338 did not change that: the two fits went to the same near-linear corner of
the family and still disagree on new flops.

## Proven (holds by construction or by exact comparison)

* **The fitted family contains the 5.18 estimate.** At the 5.18 parameters it equals `estShare` at every heads-up pot
  of a six-max chart, to 1e-9 (2.2e-16 at the benchmark pot).
* **`estShare3` is the value the engine trains with** at every three-way pot of the chart (30 pots, largest
  difference 1.6e-15).
* **Nothing that existed behaves differently.** Every source file outside the listed changes is the 5.25 file. Every
  B0 comparison against the rebuilt 5.25 programs is identical (VALIDATION-5.26.md). The preflop chart model of 5.25
  and of 5.26 train to the same bytes, and the four chart libraries keep their bytes.

## Tested here (development machine, Wine, hosted Windows runner)

* **Item 8:** all 164 flop solves, the two fits, the held-out comparison and the three charts ran on this machine.
  They are measurements on this machine, with the statistics of CONVERGENCE-5.26.md.
* **Item 10:** the full three-way pipeline on one flop (half against full budget 0.61 points). It is a check of the
  pipeline, not a verdict.
* **The PC kit** ran end to end here in quick form. The hosted Windows runner ran it with Node.js off its path, which
  makes the kit download and check Node.js: WINDOWS-CI-5.26.md, beside the archive.
* **Self-tests and regression suite:** see VALIDATION-5.26.md.

## Untested on your hardware

* Everything on your PC: Windows 11, i7-13700F, 16 GB, RTX 4060 Ti. 5.26 has not run there.
* **The one verdict that waits for your PC:** item 10, by `Run 5.26 preflop fit on this PC.bat`. The run time is
  estimated from this machine, not measured on yours.

## What to run

WINDOWS-TESTS-5.26.md:

1. `Run 5.11 to 5.26 validation.bat` (send back `EightMax-5.26-results.zip` and the exit status).
2. `Run 5.26 preflop fit on this PC.bat` (send back `EightMax-5.26-pc-results.zip`).

`Allow EightMax programs in Defender.bat` is unchanged; run it first if Defender removes or blocks a program.

No percentage of GTO is stated anywhere in this release.
