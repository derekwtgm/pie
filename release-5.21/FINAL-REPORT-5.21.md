# EightMax 5.21: final development report (four fixes)

Build `a03b4ec393af1d3a`, successor of 5.20 (`85e8d7f80087729b`). No new feature. No new format or rule identifier.

## 0. The short version

| | What was asked | Status |
|---|---|---|
| Baseline | rebuild 5.20, its regression suite, every self-test | 10 of 10 artifacts identical; 17 of 17 self-tests exit 0; suite: 823 of 831 passed in the full run, the other 6 pass alone (load, and an extraction detail) |
| Fix 1 | a tour-5.15 or satellite study trained from the page on the desktop host cannot import the host's state | **fixed** (page only); regression test fails on 5.20 (7 of 10), passes on 5.21 (10 of 10) |
| Fix 2 | bounty training rule of 5.15 failed on 4 of 32 pairs | **not a defect by the rule written beforehand: slow convergence**, and the 5.15 rule could never pass three of the four (they converge at the plain rate from further away); budgets given; **one unexplained jump** in one seed with the old 5.10 streams |
| Fix 3 | stop steering to Compact; warn; Detailed default where it fits in 16 GB; keep fixtures and saved studies; report the cost | **done**: warning in the form, Fast preset Detailed (it fits: at most 4.95 of 48 MiB); fixtures and saved studies unchanged; cost: 4.6 to 27 times the memory, 0.14 to 0.59 times the speed; Detailed fits 16 GB at full budgets on flop games, not on preflop games |
| Fix 4 | trace the heads-up core disagreement without rake; a full-precision check of native root values; a better agreement rule; which core to trust | **cause found** (regret matching at exact ties, broken by rounding noise after chance nodes); `/api/check64` added; the cores **agree** by the new rule (A1-A3) on 4 of 4 presets, nine cores; trust the JavaScript core's figure. The pre-registered cause rule failed as written on 2 of 4 presets; the cause was found after it |
| Small | stale Windows-script comment; the flaky 0.15-second test | both fixed |
| B0 | without the fixes' options, every program writes the bytes of 5.20 | **holds**: identity57 225 of 225, every fixture 224 of 224, heads-up 12 of 12 for each core, fixtures 26 of 26, JavaScript engine 119 of 119, continuation 24 of 24 |
| Delivery | ZIP, identity file, checksums, reports, branch, one launcher 5.11 to 5.21 | `release-5.21/` of branch `ccr-17f14d5d-xtmb5w`; `Run 5.11 to 5.21 validation.bat` |
| Hosted Windows runner | the one launcher, Windows PowerShell 5.1, no GPU | **exit 0**: 480 checks passed, 0 failed, 2 skipped (the GPU sections); "fixes 5.21" 7 of 7 |
| Your PC | | **untested**, and 5.11 to 5.20 with it |

## 1. How the release ran

* The baseline first (VALIDATION-5.21.md, section 1).
* The rules (`validation/5.21/plan.json`) were committed at 2026-12-01 16:23 UTC (`460fb35`), before any measurement
  of fixes 2 to 4; fix 1's regression test had been run against 5.20 (it failed, as intended) and the fix written.
  **Amendment 1** (16:44 UTC, `043d3d1`), before the last rungs of fix 2: the budgets are deals, and `mwcli` counts
  updates of 4 deals; 5.15's own table headed "deals" is in updates (CONVERGENCE-5.21.md, section 1.3). One count in
  the plan was wrong and is corrected in the report, not in the plan: 11 shipped fixtures use Compact, not 13.
* Measurements on the development machine (4 logical processors) while other runs shared it: the fix-3 speeds are
  paired back to back; the absolute speeds are not your PC's.

## 2. What was built

* **Fix 1** (`web/lib_wide.js`, `web/worker.js`): `EM.hostStudyId` (the JavaScript copy of the host's `rbStudyId`);
  import accepts the page's identifier or the host's derived one for the study's payoff model; `exportForHost`
  writes a page-trained state under the host's identifier and payoff fields after checking they derive from the
  page's. No native change.
* **Fix 3** (`web/lib_river_ui.js`): the warning, the Fast preset with Detailed.
* **Fix 4** (`native/hu_check521.h`, `solver.c`, `solver.h`, `server.c`; `web/lib_postflop.js`): `/api/check64` (the
  stored strategy in double: root values, best responses, interval, the float32 figure beside it); `check64` for the
  JavaScript and WebAssembly cores; two test options for the precision experiment, off unless set.
* **Tests and tools:** `tests/v521.test.js`, `tests/v521_import.test.js`, `tools/hu521.js`, `compact521.js`,
  `compact_ui521.js`, `import521_record.js`, `windows521_data.js`; `validation/5.21/ladder521.py`, `b0_521.sh`,
  `release521.py`, `diagnostics/tie521.sh`.
* **Windows:** `validate_windows521.ps1` (every section of 5.20 plus "fixes 5.21") and the one launcher
  `Run 5.11 to 5.21 validation.bat`, both written by `launchers/make_script521.py`.

## 3. Rules written before measuring, and their outcomes

| Rule | Outcome |
|---|---|
| B0: without the fixes' options, the bytes of 5.20 | **holds** in every check (VALIDATION-5.21.md, section 2): 225 of 225, 224 of 224, 12 of 12 (x4 cores), 26 of 26, 119 of 119, 24 of 24 |
| Fix 1: the test fails on 5.20, passes on 5.21, controls pass on both | **holds** |
| Fix 2: defect (no fall by 2, or seeds disagree) or slow convergence | **slow convergence**: L1 all five variants fall (8M to 40M deals: x9.4 to x25), seeds agree within 3.1e-5 of the unit; L2 pko x84, ko x100 from 40M to 400M; 25 of 25 units at 8M deals reproduce 5.15 bit for bit |
| Fix 2: the mechanism statement (mixed under bounties, pure without) only if its condition holds | **not made**: plain also has information sets below 0.99 |
| Fix 3: Detailed in the Fast preset if it fits 48 MiB after 1,000 updates on every Compact fixture | **holds** (11 of 11; largest 4.95 MiB) |
| Fix 3: Detailed fits 16 GB at the fixture's largest budget | flop games 3 of 3 yes; preflop games 0 of 8 |
| Fix 4: A1, A2, A3 (agreement) | **hold** on 4 of 4 presets, 9 cores, every checkpoint |
| Fix 4: cause = precision amplification | **holds** on 2 of 4 (Ks7d2c, Td6s5s); **fails as written** on Qh8s4d and Jc9c3h (the native clause) |
| Fix 4: the core to trust | **the JavaScript core** (its figure is its double evaluation; native within 1.8e-5 points) |
| Timing test: 20 of 20 alone and in the suite | 20 of 20 alone; passed in the full suite (846 tests, 844 passed, 0 failed, 2 skipped) |

## 4. Findings after the measurements (they change no verdict)

* **Fix 4, the cause.** On a river spot (no chance node) every core stays within 1.5e-6 points; after a chance node
  the cores part within a few iterations. Counting regrets within rounding noise of zero as zero (an experimental
  patch on a copy of the source) brings JavaScript float32 against double storage from 0.069-0.252 to 2e-6-2e-5
  points, and native against JavaScript from 0.02-0.74 to 0.0007-0.0017 points, on every preset. Regret matching is
  discontinuous at exact ties, and each core breaks them with its own rounding. Not a defect: every core converges
  and no interval excludes the game value. Snapping ties would change training (a new identifier); not done.
* **Fix 4, the Windows build.** On your processor the host uses its AVX2 build, compiled with FMA contraction (the
  multiway engine is compiled without it; the heads-up solver never was). It is one more rounding order; under
  Wine it satisfied A1-A3 like the others.
* **Fix 2, seed 5143 of pko with the 5.10 streams.** NashConv fell evenly to 1.5e-7 of the unit at 38.8M deals,
  then one seat's gain climbed 20,000-fold within about 20,000 updates from update 9,707,000, and stayed. With the
  philox64 streams the same seed fell evenly. Cause not established; consistent with the stream repeats that 5.11
  proved for the 5.10 streams under frozen batches. Recommendation: philox64 for long bounty trainings.
* **Fix 3.** On preflop games Detailed has the same number of strategy rows as Compact; its memory is the hand-group
  dictionary, one key per sampled board, which grows almost linearly with deals.

## 5. Proven, tested, untested

* **Proven:** for any strategy profile of a two-player zero-sum game, the value lies in [-BR1, BR0] (A1 is a theorem,
  so a violation would prove a defect; none occurred); the host's derived identifier is a deterministic function
  (FNV-1a and a 64-bit mix) that the page reproduces bit for bit on every shipped bounty and satellite fixture.
* **Tested** on the development machine and, for the Windows programs, under Wine and on a hosted Windows runner:
  everything in sections 3 and 4.
* **Untested on your hardware:** 5.11 to 5.21 entirely; the GPU; 24 logical processors; Windows 11; the interface
  by hand. And untested anywhere: whether the pko jump of seed 5143 is the streams; Detailed at the full budget of a
  preflop fixture (projected, not run).

## 6. Decisions I made that are yours to overrule

1. **Fix 1 changes the page, not the host.** The host already wrote a correct, protected identifier; changing it
   would have changed native bytes. A page-trained `.emstudy` of a bounty study opened directly on the desktop host
   ("Open external-sampling archive") still goes through the host's own check, which 5.21 did not touch.
2. **Fix 3: the Fast preset is Detailed everywhere** (it fits by the rule); the 11 large fixtures keep Compact so that
   their recorded results stay reproducible; the warning appears when you open one.
3. **Fix 4: no tie-snapping in 5.21.** It would make the cores agree step by step, but it changes training.
4. **Fix 2: no change to any trainer.** The finding is a recommendation (philox64 for long bounty trainings).
5. **The comment of `validate_windows520.ps1` was corrected in place**, and its generator with it, so the file is
   still the generator's output; the 5.20 build identifier no longer matches this tree (it never needed to).

## 7. What to run, and what to send back

`Run 5.11 to 5.21 validation.bat`, once (WINDOWS-TESTS-5.21.md). Send back `EightMax-5.21-results.zip` and the
overall exit status it prints.
