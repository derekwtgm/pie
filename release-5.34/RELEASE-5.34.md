# EightMax 5.34

5.34 succeeds 5.33 (build `c120f595c7f7c533`). It is one release with three parts:

1. **Check G534:** do the round-2 values beat the 5.18 estimate at the round-1 ranges, against 164 fresh random flops?
2. **The one retest** of UTG Raise 2, BB Call 1.
3. **The launcher** that runs the 1,440 solves of parts 1 and 2 on your PC.

Nothing is decided in 5.34: every verdict needs zips from your PC.

* **No program changes:** no page source, no native source, no chart model and no library changed. The page and the
  programs differ from 5.33 only by the version and build identifier they carry; B0 checks this.
* **No chart is built.** pf-5.31-fs-v1 is still not shown first. The 5.18 chart is the default, and "5.33 flop solves
  (experimental)" stays selectable for six-max 25 bb.
* **Kept byte for byte:**
  * the engine, the hosts, the page sources, every chart model and library (pf-5.31-fs-v1 included) and every flop set;
  * the round-2 kit of 5.33 and its launcher, and the 5.32 kits;
  * all saved studies, fixtures, states and checkpoints, which load as before.

The plan was written and committed (`f73ec6f`) before anything was drawn or measured. The fresh flops, the power
statement and the retest's chance were committed next (`f85e538`), before any solve. The plan has no amendment.

## Baseline

5.33 was rebuilt byte for byte (build `c120f595c7f7c533`, 5 of 5 artifacts identical). The self-tests and the
regression suite results are in `validation/5.34/baseline-5.33.txt` and VALIDATION-5.34.md, section 1.

## Your 5.33 results

Filed byte for byte in `release-5.33/pc-results/` and checked (`CHECK-5.33-results.md`):

* 552 passed, 0 failed, 0 skipped, 0 untested;
* build `c120f595c7f7c533`;
* every one of the 8,112 SHA256SUMS lines matches;
* the section "5.33": 7 of 7;
* OpenCL and CUDA passed.

## Your round 2 of 5.33

It arrived during 5.34, after `plan-5.34.json` was committed, and was opened only then. Filed byte for byte in
`release-5.33/pc-results/` and checked (`CHECK-5.33-round2-results.md`):

* COMPLETE: 896 of 896 solves, 128 in each of the 7 pots, each folder holding exactly its results;
* every result belongs to its job and holds 169 finite `num` and `den` for both players;
* its report, recomputed here from the raw files with the unchanged tool, is byte for byte the report your PC wrote;
* 12 flops, in all 7 pots, were solved both on your PC and here: all 12 are identical, number for number;
* one solve of 896 stopped at the solver's cap of 150 iterations, at 0.653% of the pot (the solver's rule since 5.19).

These are the set values of G534. 5.34 files round 2 and does not show the chart first: G534 is not decided. Rule F4 of
5.33 (chart R2 against R1) is not computed, because it needs the chart R2 and no chart is built in 5.34.

## Part 1: check G534 (not decided)

**What is compared:** the round-2 values (the mean of set 1 and set 2 from your round-2 zip) against the 5.18
estimate. This is done on the 7 corrected pots at their round-1 ranges, against 164 fresh random flops
(refset-5.34-v1).

**About the flops:** none of them is one of the 5.26 reference flops or of flopset-5.32-v1. Those excluded flops hold
20.4% of the flop weight.

**The rule:** G534 passes if and only if both of these hold:

* the pooled gain over the 7 pots, weighted by share of deals, has a bootstrap 95% lower bound above 0;
* no pot has a gain below 0.

V11 and A11 per pot are reported, not deciding.

**Stated before measuring:** if the true gain is what Stage A measured, G534 passes with a probability of about 99.7%
(1,000 simulated references; Monte Carlo standard error 0.2 points). The limits are stated in CONVERGENCE-5.34.md.

**Consequence (fixed in the plan):**

* G534 is now a gate. pf-5.31-fs-v1 is shown first only if F1 to F6 pass and G534 passes.
* If G534 fails, the chart stays selectable and experimental, and the report names the pots that lost ground.

## Part 2: the retest of UTG Raise 2, BB Call 1 (not decided)

* **The pot:** 3.62% of deals. It failed F1 by a hair (lower bound of D2 −0.50e-4).
* **Solves:** set 1, set 2 and the same 164 fresh flops at its round-1 ranges, 292 solves.
* **The rule:** V11 and A11, as in F1.
* **The chance, stated before measuring:** with no true gain, the chance of passing is at most about 2.5% for this
  attempt, and at most about 5% over both attempts.
* **Consequence:**
  * pass: the pot is a candidate for correction in a later chart, under a new chart model identifier;
  * fail: it keeps the 5.18 estimate, with no third attempt.

## Part 3: the launcher

**`Run 5.34 chart check on this PC.bat`:** 1,440 solves (1,148 for part 1, 292 for part 2).

* **Runtime:** about **6.4 hours on your PC (an ESTIMATE, 5 to 12)**, from your Stage A seconds per solve.
* **How it runs:**
  * resumable;
  * at most 6 solves at a time, inside the thread limit;
  * one pot finished before the next;
  * it times its first 6 solves and prints an estimate.
* **Refusals:** it shares the lock of the other long launchers and is refused (exit 3) while one runs.
* **Results:** one zip whenever it stops, with the raw `num` and `den` of every solve.
* **The quick trial:** run under Linux, under Wine with the Windows Node.js (the same numbers), and on the hosted Windows
  runner (WINDOWS-CI-5.34.md).

## Launchers

* **`Run 5.11 to 5.34 validation.bat`** covers 5.11 onward. It **refuses to start** (exit 3, with the reason), in any
  folder, while any of these runs on the PC:
  * Stage A or the three-way test of 5.32;
  * round 2 of 5.33;
  * the chart check of 5.34.
* **`Run 5.34 chart check on this PC.bat`:** refused while any of those runs (in any folder); it shares the lock in its
  own folder.
* **`Allow EightMax programs in Defender.bat`:** unchanged from 5.24.
* **The round-2 launcher of 5.33 and the 5.32 launchers:** shipped byte for byte.

## What has not been run

* Nothing of 5.34 has run on your PC.
* The hosted Windows runner's result is in WINDOWS-CI-5.34.md.
* Neither G534 nor the retest has been decided.
