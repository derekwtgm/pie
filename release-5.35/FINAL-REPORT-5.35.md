# EightMax 5.35: final report

Build `2e68f567199245a4`, version 5.35, on branch `ccr-41954eea-d8hzru`.

* **The rules came first.** The 5.34 baseline was verified, and then `plan-5.35.json` was committed (`85dbac2`). Both
  happened before the R2 table was written, before R2 was solved, and before any number of R2 was known. The plan has
  no amendment.
* **Rule F4 FAILS.** The round-2 chart R2 moved 9.61 points from the round-1 chart R1. F4 asks for less than the twin
  difference, 3.20 points.
* **Nothing is shown first.** The 5.18 chart stays the default for six-max 25 bb, and R2 is offered as a third,
  experimental chart. There is no round 3.
* No percentage of GTO is stated.

## Baseline

* **Rebuild:** 5.34 was rebuilt byte for byte from the delivered archive (build `93c7fae24fb09741`, 5 of 5 artifacts).
* **Self-tests:** 17 of 17 exited 0, with no check failed.
* **Regression:** 1,004 tests, 1,001 passed, 0 failed, 3 skipped (root permissions, OpenCL, no PowerShell). Nothing
  was run again.

## R2: what was done and what came out

1. **Preconditions: all pass.** They check that:
   * your round-2 zip is the filed one;
   * the unchanged tool of 5.33 writes its values again byte for byte from the raw files;
   * an independent Python recomputation gives all 2,366 corrections exactly;
   * the 7 pots are those F4 called in 5.33;
   * the 5.33 rules are written again byte for byte.
2. **The table:** the corrections of your round-2 values for the 7 pots. Measured at R1's ranges, every correction is
   smaller than at chart E's ranges. The pots where the small blind acts changed the most.
3. **The chart:** R2 was solved twice, and the state is byte for byte the same (the json too, apart from its wall
   time). 900 iterations; exploitability 0.00042 bb a hand, packed 0.00050.
4. **F4:** d(R2, R1) = **9.615** points against d(C1, C2) = 3.196, so it **FAILS**. The value is recomputed in Python
   and agrees exactly. The main moves:

   | | R1 | R2 | 5.18 |
   |---|---:|---:|---:|
   | small blind first in: limp | 46.9% | 56.5% | 60.2% |
   | small blind first in: raise | 38.5% | 29.8% | 9.6% |
   | big blind facing an open: call | 54.1% | 48.9% | 39.7% |

   The values measured at R1's ranges pull the chart part of the way back toward 5.18. The chart has not settled in two
   rounds.
5. **F3: PASSES** (0.00050 against 0.0015).
6. **Shown first?** F1, F2, F3, F5 (B0), F6 and G534 pass; F4 fails. **No.**

## What changed for you

* **The page, six-max 25 bb:** three charts.
  * "5.18" is shown first.
  * "5.33 flop solves, round 1 (experimental)". Its note says round 2 exists.
  * "5.35 flop solves, round 2 (experimental)". Its note says:
    * which 7 pots use flop-solve values (34.3% of deals);
    * that UTG Raise 2, BB Call 1 keeps the estimate (4.1%), although its retest passed in 5.34;
    * that F4 failed, and by how much.
* **A choice made earlier on the page is kept.**
* **New library:** `web/lib_deeplib535.js`, the chart model pf-5.31-fs-v1-r2.
* **Kept byte for byte:** every other library, round 1 included.
* **Nothing else changed:** the engine, the hosts, every other chart model, the kits and the launchers of 5.32 to 5.34
  are unchanged. B0 checks this.

## UTG Raise 2, BB Call 1: proposal only

It could enter a later chart under a new model identifier. That chart would need:

* twins built here from values that already exist;
* a round 2′ on your PC, about 5 hours;
* a fresh gate like G534, about 6.4 hours.

That is about 11 hours, an ESTIMATE, over two releases.

**My judgement, not a computed figure:** under the same two-round rule, that chart would most likely fail F4 again. The
obstacle is how far the 7 pots already in the chart move between rounds. A different round rule, such as more rounds or
a damped step, would be a new decision rule, and a plan would have to fix it before measuring. Whether to go on is your
call. CONVERGENCE-5.35.md has the details.

## Failures and shortfalls, stated plainly

* **F4 failed.** pf-5.31-fs-v1 is not shown first, in either round. This is the outcome the rule exists for, not a
  fault of the tools. Two rounds of PC time (Stage A and round 2) and
  the chart check of 5.34 have not produced a chart that is shown first.
* **A slip in my new test:** the B0 test of `v535` first ran its model script without loading the six-max library, and
  failed when I ran `v535` alone, before the build. The test was corrected before the build (a test is in the
  fingerprint), and it passes.
* **The archive size:** with R2's state the archive would pass the repository's 100 MiB limit. The state (1.9 MB) is
  delivered beside the archive, with its SHA-256 recorded inside it, as the Stage B states of 5.33 were.
* **PowerShell does not run here.** `validate_windows535.ps1` and the busy check are tested only on the hosted runner
  (WINDOWS-CI-5.35.md, written after delivery) and on your PC.
* **The first build failed a regression test, the same slip as in 5.34.** Build `987e913c12f89170` failed test 535:
  eight old tests (`v59`, `v511`, `v513` to `v518`) still named the 5.34 script in the workflow check. 5.34 had updated
  that line at its version change, and I did not in 5.35.
  * After that, I compared every old test that 5.34 changed with 5.35, line by line. The eight are corrected, and the
    page-reading old tests not yet run passed on the corrected tree (39 of 39).
  * The second build, `2e68f567199245a4`, is the delivered one. No program source changed between the two.
  * The first build was not packaged.
* **My B0 script failed its own check (p) twice on the second build.** First its copy of the sources lacked
  `.github/workflows`, so no page was built. Then its test for the absent library matched a mention in `app.js`. Both
  are corrected in the script, which is not in the fingerprint. B0 ran a third time and every check, (a) to (q), exits
  0. VALIDATION-5.35.md, section 0, has the records of all three runs.
* **The first regression run of the second build was cut off at test 963** by the 2-hour limit of the background task
  I ran it in. In that run, test 520 (a timed scheduling decision, a known load-sensitive test) failed while B0 ran
  beside it. The suite was run again in full; test 520 passed there.
* **The first packaging run failed in my new 5.35 check.** The check read F3 and F4 in `decision.json` as records; they
  are booleans. Every earlier check of that run had passed. The check is corrected and the archive was made again; the
  second run is the one delivered.

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* 5.34 rebuilt byte for byte (5 of 5); 5.35 built twice more, byte for byte (9 of 9 artifacts identical).
* Your round-2 values recompute byte for byte from the raw files. Python gives every correction exactly.
* R2 solved three times (twice for the release, once in the suite), with the same state each time.
* F4 and the distances in two independent implementations, which agree exactly.
* The library decodes to R2's packed chart, character for character.
* Nothing that existed changed (B0): every check of B0, (a) to (q), exits 0. The engine, the hosts, every chart model,
  every other library (round 1 included), every flop set and every kit keep their bytes; every page source but `app.js`
  is the 5.34 file; the page built without the round-2 library passes the 5.33 browser check, as the 5.34 page does.

**Tested on the development machine (Linux, 4 processors) and under Wine:**
* The page in Chromium: 17 of 17 checks.
* The regression suite: 1,016 tests, 1,013 passed, 0 failed, 3 skipped (each with its reason). Self-tests 17 of 17.
* The packaged archive under Wine.

**Hosted Windows runner:** WINDOWS-CI-5.35.md, written after delivery.

**Untested on your hardware:** all of 5.35.

**Not claimed:** no chart here is validated against a full solve of the six-player game, and no percentage of GTO is
stated.

## For you, in order

There is no long launcher in 5.35.

1. **Extract 5.35 into a new, empty folder.** (If Defender blocks a program, run `Allow EightMax programs in
   Defender.bat` first.)
2. **Run `Run 5.11 to 5.35 validation.bat`** (about 75 to 200 minutes). Send back `EightMax-5.35-results.zip` and the
   exit status.
3. **Optional:** open `EightMax-Offline.html` and look at six-max, 25bb: three charts, "5.18" first.
4. **Tell me whether to go on** with the proposal for UTG Raise 2, BB Call 1, with a new round rule, or neither.

Files to send back, exactly:
* `EightMax-5.35-results.zip`

with the exit status of the launcher.
