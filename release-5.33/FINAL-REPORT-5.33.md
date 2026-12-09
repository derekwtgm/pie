# EightMax 5.33: final report

Build `c120f595c7f7c533`, version 5.33, on branch `ccr-41954eea-d8hzru`. The rules came first. `plan-5.33.json` was
committed (`3ca27c3`) before any chart was solved. Rules F1 to F6 and the stop rule are those of `plan-5.32.json` word for
word, and the plan has no amendment. **Nothing is shown first:** rule F4 is not decided. The 5.18 chart stays the default
for six-max 25 bb. No percentage of GTO is stated.

## Baseline

5.32 rebuilt byte for byte from the delivered archive (build `a1b8c70b51535672`, 5 of 5 artifacts). Self-tests 17 of 17
exited 0. Regression: 975 tests, 972 passed, 0 failed, 3 skipped (root permissions, OpenCL, no PowerShell). Those are the
totals of 5.32's own run; nothing was run again.

## What was decided

| Rule (from plan-5.32.json, word for word) | Result |
|---|---|
| F6: your Stage A results recomputed from the raw `num` and `den` | **PASS**: bit for bit with the shipped tools; to 2.0e-14 by an independent Python recomputation, with every verdict the same; every F6(b) check passes |
| F1: V11 and A11 per pot | **6 of 7 PASS**. **UTG Raise 2, BB Call 1 FAILS**: the D2 lower bound is −0.50e-4. It keeps the 5.18 estimate |
| the stop rule (fewer than three passing pots: stop) | GO ON (6 pass; at most 0.175 expected by chance) |
| F2: twin charts C1 (set 1) and C2 (set 2) closer to each other than either to 5.18 | **PASS**: d(C1, C2) = 3.20 points against min(26.84, 30.04) |
| F3: round-1 chart R1 exploitability | **PASS**: 0.00073 bb a hand packed (limit 0.0015) |
| F4: did the ranges settle? | **NOT DECIDED.** R1 moved the ranges of all 7 corrected pots by 2.1 to 8.1 times the twin difference, so round 2 is called. Its estimate here is 7.84 hours, over the plan's 6 hours, so it ships as a PC launcher and has not run |
| F5: nothing old changes | **PASS** (B0 (a) to (n), all exit 0): every chart model trains to the 5.32 bytes; every library keeps its bytes; old files load as before |
| shown first only if F1 to F6 all pass | **not shown first.** F4 is the rule that is not met. It did not fail by a margin; it was not decided, because its second round has not run |

**What the plan fixed before measuring** (step 2):

* **Corrected pots:** the six Stage A pots that passed F1, and the benchmark pot BTN Raise 2, BB Call 1. The benchmark
  is corrected from its flopset-5.32-v1 solves of 5.32 item 11, and qualifies under the tests of F1 on that pot (item 11
  PASS). It is not counted in the stop rule.
* **UTG Raise 2, BB Call 1** keeps the 5.18 estimate.
* **Round 2** runs on the development machine only if its estimate is under 6 hours; otherwise on your PC, with the lock.
* At most two rounds.

## The chart, on the page

* `web/lib_deeplib531.js` (EM.DEEP_LIB531, model pf-5.31-fs-v1, six-max 25 bb only) holds R1 with `first: false`.
* Six-max 25 bb gets a "Chart" row: "5.18" (default) and "5.33 flop solves (experimental)". Eight-max and the other
  depths are unchanged. A browser test checks the built page: 10 of 10.
* For this chart the page states:
  * the 7 pots with values from flop solves: 37.4% of deals;
  * UTG Raise 2, BB Call 1 keeps the estimate: 3.6%;
  * the other flop pots keep the estimate: 5.6%.

## What changed, in plain numbers (R1 against 5.18; reported, not deciding)

Full tables are in CONVERGENCE-5.33.md, step 5. The largest moves:

* **SB first in:**
  * raise 9.6% → 38.5%;
  * limp 60.2% → 46.9%;
  * all-in 12.4% → 0.1%;
  * fold 17.7% → 14.5%.
* **BB against the opens:**
  * the fold falls by about 17 to 24 points against the HJ, CO, BTN and SB opens; against UTG it barely moves;
  * against the BTN: fold 36.5% → 18.1% and call 45.2% → 61.5%.
* **SB after SB limp, BB raise:** fold 38.2% → 12.7%, call 49.0% → 65.1%, all-in 12.8% → 22.2%.
* **First-in raising from UTG to BTN:** moves by 0.2 to 1.7 points.
* **The 15 hand classes that moved most:** all switch by 100 points at the edge of an opening range. 14 are larger than
  the twin difference. 87o on the BTN is inside it.
* **Inside the twin difference:**
  * the BB's all-in against the CO;
  * the BB's 3-bet and all-in against the SB.

  Everything else listed is larger.

These are round-1 numbers. F4 says the ranges have not settled, so they are not results yet.

## Stage B: a proposal only (nothing built)

| chart | pots | share of deals | solves | estimate on your PC (range) |
|---|---|---|---|---|
| six-max 40 bb | 8 | 31.0% | 2,336 | about 11.7 hours (4.9 to 26.0) |
| eight-max 25 bb | 8 | 27.9% | 2,336 | about 9.9 hours (4.9 to 26.0) |
| eight-max 40 bb | 8 | 24.4% | 2,336 | about 10.8 hours (4.9 to 26.0) |

The estimates use your measured Stage A seconds per solve. **Assumed, not measured:** a 40 bb solve takes as long as a
25 bb solve of the same kind of pot.

## Failures and shortfalls, stated plainly

* **UTG Raise 2, BB Call 1 fails F1** (by 0.50e-4 on the D2 lower bound). It keeps the 5.18 estimate.
* **F4 is not decided, so nothing is shown first.** Round 2 was not run here: the plan's estimate for this machine is 7.84
  hours, over its 6-hour limit.
* **The round-2 runtime on your PC is an estimate** (about 4.4 hours, 3 to 8). It uses your Stage A seconds, but at the
  ranges of chart E, not R1.
* **The lock does not cover the 5.32 folder.** The 5.32 launchers are shipped unchanged, and they know only the lock of
  their own folder. If round 2 runs in the 5.33 folder, the 5.32 three-way test or Stage A started **from the 5.32
  folder** is not refused. The plan said the 5.32 launchers would be refused while round 2 runs. That holds only in the
  same folder, and at round 2's start (the busy check). WINDOWS-TESTS-5.33.md says so.
* **The lock and the busy check cannot run here** (no PowerShell). They are tested only on the hosted runner
  (WINDOWS-CI-5.33.md).
* **Stage B's 40 bb times are not measured.**
* **The first hosted Windows run failed two checks of my new validation section "5.33".** That run used build
  `fe2d163df4f1eb4a`, pushed in commit `f3e5e65`. **Your `Run 5.11 to 5.33 validation.bat` would have exited 1 the
  same way.** Both faults were in my PowerShell, not in what it checks:
  * the busy check read an empty output as null and called a method on it;
  * the 5.32-kits check built its message starting with a number.

  This machine has no PowerShell, so only the hosted runner could find them. I fixed both, added a test that finds them,
  built again (`c120f595c7f7c533`, the one delivered) and ran everything again. The hosted workflow also misread the
  exit codes of the refused launchers (my fault too); it is corrected. WINDOWS-CI-5.33.md has both runs.
* **On the delivered build, no test failed:** the regression suite, the self-tests, B0 and the reproducible build.

## The validation launcher and the three-way test

**`Run 5.11 to 5.33 validation.bat` may NOT run while the three-way test is running.** At its start it looks at the
running processes (Win32_Process). If Stage A or the three-way test of 5.32, or round 2 of 5.33, is running, in any
folder, it runs nothing and exits with status 3. It prints:

> REFUSED: The validation of 5.11 to 5.33 does not run while the three-way test of 5.32 runs (process …)

followed by the reason: that run uses most of the processors and of the memory for many hours, and running both at once
could make it run out of memory and would slow both. Run the validation after the three-way test has finished. Round 2 refuses the same way.

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* 5.32 rebuilt byte for byte; 5.33 built twice more, byte for byte (9 of 9 artifacts identical).
* Your Stage A zip is filed byte for byte, and every F1 number and verdict recomputes bit for bit from its raw `num` and
  `den`.
* The 5.32 three-way kit and pf-5.32-3r-v1, the Stage A kit and both 5.32 launchers are shipped byte for byte (B0 (n)).
* The correction tables, C1, C2 and R1, F2 to F4, the decision, the changes and Stage B reproduce from the stored inputs.
  The suite solves the three charts again and gets the same bytes.
* Nothing that existed changed: B0 (a) to (n), all exit 0. mwcli, the hosts and eqtime have no source change. Every chart
  model trains to the 5.32 bytes. Every chart library, flop set and kit keeps its bytes.

**Tested on the development machine (Linux, 4 processors) and under Wine:**
* the round-2 quick trial: Linux and Wine identical number for number;
* the page (Playwright, 10 of 10);
* the regression suite: 992 tests, 989 passed, 0 failed, 3 skipped (each with its reason);
* self-tests 17 of 17;
* the packaged archive under Wine.

The bootstrap intervals and the twin comparison carry sampling error from the choice of flops.

**Hosted Windows runner:** WINDOWS-CI-5.33.md, written after delivery. It covers the validation launcher, the round-2
quick trial, the lock and the busy check.

**Untested on your hardware:**
* all of 5.33;
* round 2, which is what your PC is asked to run;
* the lock and the busy check, anywhere but the hosted runner.

**Untested anywhere:** round 2 in full and rule F4; any chart of six-max 40 bb or eight-max on flop solves; the time of a
40 bb solve.

## For you, in order

1. **Let "Run 5.32 three-way test on this PC.bat" finish** (about 16 hours). Send back
   `EightMax-5.32-threeway-results.zip` and the exit status. 5.33 does not use it; it will be filed and worked on alone,
   as you asked.
2. **Extract 5.33 into a new, empty folder.** (If Defender blocks a program, run `Allow EightMax programs in Defender.bat`
   first.)
3. **After the three-way test has finished, run `Run 5.11 to 5.33 validation.bat`** (about 75 to 200 minutes). Send back
   `EightMax-5.33-results.zip` and the exit status.
4. **Then run `Run 5.33 round 2 on this PC.bat`.** ESTIMATE about 4.4 hours (3 to 8). It can be closed and restarted.
   Send back `EightMax-5.33-round2-results.zip` and the exit status.
