# EightMax 5.34: final report

Build `93c7fae24fb09741`, version 5.34, on branch `ccr-41954eea-d8hzru`.

* **The rules came first.** `plan-5.34.json` was committed (`f73ec6f`) before any flop was drawn or solved. The fresh
  flops, the power statement and the retest's chance followed (`f85e538`), before any solve. The plan has no amendment.
* **Nothing is decided in 5.34:** G534 and the retest need the chart-check zip from your PC. Your round-2 zip arrived
  during 5.34 and is filed and checked: it is complete.
* **Nothing is shown first:** the 5.18 chart stays the default for six-max 25 bb.
* No percentage of GTO is stated.

## Baseline

5.33 rebuilt byte for byte from the delivered archive (build `c120f595c7f7c533`, 5 of 5 artifacts). Self-tests 17 of 17
exited 0. Regression: 992 tests, 989 passed, 0 failed, 3 skipped (root permissions, OpenCL, no PowerShell). Those are the
totals of 5.33's own run; nothing was run again.

## Your 5.33 results

Filed byte for byte (`release-5.33/pc-results/EightMax-5.33-results.zip`) and checked:

* 552 passed, 0 failed, 0 skipped, 0 untested;
* build `c120f595c7f7c533`;
* 8,112 of 8,112 SHA256SUMS lines match;
* the section "5.33": 7 of 7;
* OpenCL and CUDA passed (i7-13700F, RTX 4060 Ti).

## Your round 2 of 5.33

It arrived during 5.34, after `plan-5.34.json` was committed (`f73ec6f`), and was opened only then. Its log shows it
finished on your PC before that commit. Filed byte for byte (`release-5.33/pc-results/EightMax-5.33-round2-results.zip`)
and checked (`CHECK-5.33-round2-results.md`):

* **Complete:** 896 of 896 solves, 128 in each of the 7 pots, in one run of 4.33 hours (its estimate was 4.4).
* **16 of 16 checks pass:** the kit matches its manifest, each folder holds exactly its results, every result belongs to
  its job and holds 169 finite `num` and `den` for both players.
* **The report recomputes byte for byte** from the raw files, with the unchanged tool of 5.33.
* **12 flops were solved both on your PC and here, in all 7 pots, and all 12 are identical number for number.** Six
  are from the 5.33 quick trial; six were solved again now.
* **Solve quality:** 895 of 896 stopped below 0.5% of the pot. One (pot 3, SB Limp, BB Check, flop Qs5h3d) reached the
  solver's cap of 150 iterations at 0.653% of the pot. That cap is the solver's rule since 5.19; the plan sets no rule
  on it. Solved again here, it gives the same numbers.
* The exit status of the launcher was not sent; with COMPLETE it should have been 0 (inferred, not seen).

* **What it is for:** these are the set values of G534. G534 is not decided until the chart-check zip arrives.
* **5.34 files round 2 and does not show the chart first.**
* **Rule F4 of 5.33 is not computed.** It compares the chart R2 with R1, and R2 must be solved. No chart is built in
  5.34.

## Part 1: check G534 (fixed now, decided later)

**What is checked:** the 7 corrected pots of pf-5.31-fs-v1 at their round-1 ranges.

* **Set values:** the mean of set 1 and set 2 from your round-2 zip.
* **Reference:** 164 fresh random flops (refset-5.34-v1, mulberry32 seed 5340001). None of them is a 5.26 reference
  flop or a flop of flopset-5.32-v1; those excluded flops hold 20.4% of the flop weight.

**G534 passes if and only if both hold:**

* the pooled gain (the 5.18 estimate's error minus the set values' error, weighted by share of deals) has a bootstrap 95%
  lower bound above 0. The bootstrap resamples the reference flops, with the same resample for every pot;
* no pot has a gain below 0.

V11 and A11 per pot are reported, not deciding.

**How likely G534 is to pass if the true gain is what Stage A measured: 99.7%.**

* This figure comes from 1,000 simulated references, with a Monte Carlo standard error of 0.2 points. It was computed
  before any solve.
* The lower bound was above 0 in 1,000 of 1,000; a pot fell below 0 in 3.
* **Limits:**
  * Stage A measured at chart E's ranges, not R1's;
  * the reference excludes 20.4% of the flop weight;
  * 164 flops stand in for the truth;
  * the bootstrap is approximate.

**Consequence (fixed now):**

* G534 is a gate. pf-5.31-fs-v1 is shown first only if F1 to F6 pass and G534 passes.
* The release that files round 2 does not show the chart first until G534 is decided.
* If G534 fails, the chart stays selectable and experimental, and the report names the pots that lost ground.

## Part 2: the retest of UTG Raise 2, BB Call 1 (fixed now, decided later)

* **Solves:** set 1, set 2 and the same 164 fresh flops at its round-1 ranges, 292 solves.
* **The rule:** V11 and A11, as in F1.
* **This is a second attempt.** With no true gain, the chance of passing is at most about 2.5% this time, and at most
  about 5% over both attempts.
* **If it passes:** a candidate for a later chart under a new chart model identifier; pf-5.31-fs-v1 is not changed.
* **If it fails:** the pot keeps the 5.18 estimate, with no third attempt.

## Part 3: the launcher

**`Run 5.34 chart check on this PC.bat`** runs 1,440 solves: 1,148 for part 1, then 292 for part 2.

* **How it runs:**
  * resumable;
  * at most 6 solves at a time, inside the thread limit;
  * one pot finished before the next;
  * it times its first 6 solves and prints an estimate;
  * the quick trial is `-Quick`.
* **Refusals:** it shares the lock of the other long launchers and is refused (exit 3) while one runs.
* **Results:** one results zip whenever it stops, with the raw `num` and `den` of every solve. Every verdict will be
  recomputed here from the raw files, together with your round-2 zip.

**Runtime on your PC, an ESTIMATE: about 6.4 hours (between about 5 and 12).**

* The figure comes from your measured Stage A seconds per solve.
* The development machine's own first solves at the new ranges give about 11.9 hours.
* Both are estimates: the ranges and flops differ from Stage A's.
* A check after the fact: your round 2 solved the same 7 pots at R1's ranges. With its seconds in place of Stage A's,
  the estimate is again about 6.4 hours. Round 2 itself took 4.33 hours against its estimate of 4.4.

## The quick trial (not a result)

* **Linux** (`-Quick -Threads 2`): exit 0, NOT COMPLETE, as a quick trial must be: the first 6 of the 164 solves of pot 1
  (BTN Raise 2, BB Call 1), in 7.5 minutes. The zip holds the raw `num` and `den` of each solve.
* **Wine 9.0 with the official Windows Node.js 22.23.5:** exit 0; the same 6 solves, identical number for number to the
  Linux run (`num`, `den`, iterations, exploitability) and to the development machine's timing solves of those flops.
* **Hosted Windows runner:** WINDOWS-CI-5.34.md (written after delivery) has the quick trial with PowerShell, the lock
  and the busy check.

## Failures and shortfalls, stated plainly

* **Two of my builds of 5.34 failed a regression test each.** Both times 5.34 changed a file that an old test reads,
  and I did not change the test:
  * the first build, `c8109630c7a06393`: nine old tests still looked for `validate_windows533.ps1` in the release tree's
    workflow (test 535 failed; I stopped the run there);
  * the second build, `36fef26dbc98d58b`: `v525` still expected the 5.25 kit's version line to end at 5.33 (test 765
    failed; 1,004 tests, 1,000 passed, 1 failed, 3 skipped).

  I corrected the ten tests and built a third time, `93c7fae24fb09741`. The tests are in the fingerprint, so the build
  changed; no program source changed. The self-tests, B0, the reproducible build and the whole regression suite were run
  again on it (VALIDATION-5.34.md, section 0). Neither earlier build was packaged.
* **A slip in the B0 evidence:** the script I adapted from 5.33 named the solver records of check (d) with 5.33's
  version numbers. The comparison was right; the names were wrong. The script is corrected, and the third build's record
  has the right names.
* **Nothing is decided.** G534 and the retest need the chart-check zip from your PC. Round 2 (the set values) is here.
* **Rule F4 of 5.33 is not computed** although round 2 is here: it needs the chart R2, and no chart is built in 5.34.
* **The chart check's runtime is an estimate:** about 6.4 hours, between about 5 and 12. It comes from your Stage A
  seconds; the ranges and flops differ from Stage A's. The development machine's own first solves at the new ranges give
  about 11.9 hours. CONVERGENCE-5.34.md shows how the figures were made.
* **The older launchers are not all refused while the chart check runs.** The 5.33 round-2 launcher and the 5.32
  launchers are shipped unchanged, byte for byte, so they do not know the chart check. Started from the 5.34 folder,
  they are refused by the shared lock. Started from the 5.33 or 5.32 folder while the chart check runs, they are not
  refused. The older validation launchers (up to `Run 5.11 to 5.33 validation.bat`) are not refused in any folder. The
  chart check itself refuses while Stage A, the three-way test or round 2 runs, in any folder. WINDOWS-TESTS-5.34.md
  says so.
* **The lock, the busy check and `run.ps1` cannot run here** (no PowerShell). They are tested only on the hosted runner
  (WINDOWS-CI-5.34.md).
* **The 99.7% chance that G534 passes is a model figure.** Stage A measured at chart E's ranges, not R1's. The reference
  leaves out 20.4% of the flop weight. 164 flops stand in for the truth.
* **The hosted Windows run comes after delivery.** Its result, pass or fail, is in WINDOWS-CI-5.34.md, delivered beside
  the archive.

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* 5.33 rebuilt byte for byte (5 of 5); 5.34 built twice more, byte for byte (9 of 9 artifacts identical).
* Your 5.33 results zip is filed byte for byte; 8,112 of 8,112 checksum lines match.
* Your round-2 zip is filed byte for byte. Its report, recomputed here from the raw `num` and `den` with the unchanged
  tool, is byte for byte the one your PC wrote. The 12 flops solved both there and here agree number for number.
* refset-5.34-v1 is drawn again from the plan's seed byte for byte: 164 distinct flops, none of the 5.26 reference or of
  flopset-5.32-v1.
* The 7 pot records of part 1 are the round-2 kit's, unchanged; `pf534.js kit` rebuilds the kit byte for byte.
* "As in F1": on your Stage A data the new code gives every F1 number bit for bit.
* Nothing that existed changed: B0 (a) to (p), all exit 0. The engine, the hosts, every chart model and library
  (pf-5.31-fs-v1 included), every flop set, the round-2 kit and the 5.32 kits keep their bytes. The page differs from
  5.33 only by its three version and build stamps.

**Tested on the development machine (Linux, 4 processors) and under Wine:**
* G534 and the retest on synthetic data: values near the truth PASS; one bad pot FAILS and is named; one small bad pot
  FAILS on condition 2 alone; a missing, extra or foreign result, or a null value, gives NO VERDICT. A separate Python
  recomputation gives the same verdicts (largest relative difference 6.5e-15).
* The power statement: 99.7% from 1,000 simulated references.
* The chart-check quick trial: Linux and Wine identical number for number.
* The regression suite: 1,004 tests, 1,001 passed, 0 failed, 3 skipped (each with its reason); self-tests 17 of 17;
  the packaged archive under Wine.

**Hosted Windows runner:** WINDOWS-CI-5.34.md, written after delivery. It covers the validation launcher, the chart-check
quick trial, the lock and the busy check (both ways, with round 2 of 5.33).

**Untested on your hardware:**
* all of 5.34;
* the chart check, which is what your PC is asked to run, and its runtime;
* the lock and the busy check, anywhere but the hosted runner.

**Untested anywhere:** the chart check in full (1,440 solves); G534 and the retest on real data.

## For you, in order

Round 2 of 5.33 has finished and is filed; nothing more is needed from it.

1. **Extract 5.34 into a new, empty folder.** (If Defender blocks a program, run `Allow EightMax programs in
   Defender.bat` first.)
2. **Run `Run 5.11 to 5.34 validation.bat`** (about 75 to 200 minutes). Send back `EightMax-5.34-results.zip` and the
   exit status.
3. **Then run `Run 5.34 chart check on this PC.bat`.** ESTIMATE about 6.4 hours (5 to 12). It can be closed and
   restarted. Send back `EightMax-5.34-chart-check-results.zip` (in the 5.34 folder) and the exit status.

While the chart check runs, start nothing from the 5.33 or 5.32 folder.

Files to send back, exactly:
* `EightMax-5.34-results.zip`
* `EightMax-5.34-chart-check-results.zip`

with the exit status of each launcher.
