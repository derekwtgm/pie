# EightMax 5.22: final development report (three items)

Build `f238e05a4e03243f`, successor of 5.21 (`a03b4ec393af1d3a`). No new format or rule identifier. Cash games and
Phase 9: out of scope, unchanged.

## 0. The short version

| | What was asked | Status |
|---|---|---|
| Baseline | rebuild 5.21 byte-identical, its suite, every self-test | **5 of 5 Windows artifacts identical** (and the Linux programs); 17 of 17 self-tests exit 0; suite 854 passed, 2 failed (both pass alone), 3 skipped (one of them passes when the 5.19 tree it looks for is linked) |
| Item 1 | rbes automatic for new studies when a seat holds 10+ hands; trainer and reason shown; explicit setting wins; legacy keeps default | **done**, with the conditions of the plan (A1-A7) and one limit from M1: Automatic does not choose rbes above a 1,536 MiB strategy budget. Old studies, fixtures, states keep their bytes and the default trainer |
| Item 2 | extend the 5.13 comparison to 64 s and 256 s on the six WIDE games; rule and withdrawal rule first; launcher | **kit delivered, not run** (it runs on your PC: about **3.6 hours**, 64 s alone about **45 minutes**); L1 self-check 12 of 12 on Linux and under Wine |
| Item 3 | six-max UTG, HJ, CO, BTN, SB, BB everywhere through one function; eight-max unchanged; display only | **done**; one table in the page, the same table in `mwcli`; Chromium 13 of 13 including the straddle |
| Suite and self-tests (5.22) | everything again on the new build | **856 tests, 854 passed, 0 failed, 2 skipped** (running as root; no OpenCL device); 17 of 17 self-tests exit 0; second build 9 of 9 identical |
| B0 | old studies and specs without the new keys write the bytes of 5.21 | **identical in every check**: 225 configurations, 224 of 224 fixtures, 26 of 26 regenerated fixtures, 119 of 119 JavaScript spots, 4 x 12 heads-up results, 24 of 24 continued trainings |
| Delivery | ZIP, identity, checksums, reports, branch, one launcher | `release-5.22/` on branch `claude/pensive-newton-v5vxf6`; `Run 5.11 to 5.22 validation.bat` |
| Hosted Windows runner | | **exit 0**: 487 passed, 0 failed, 2 skipped (no GPU); section "5.22" 7 of 7 (pre-release archive of this build; the delivered archive: WINDOWS-CI-5.22.md) |
| Your PC | | **untested** |

## 1. How the release ran

* The baseline first (VALIDATION-5.22.md, section 1): nothing mismatched, so work started.
* The rules (`release-5.22/plan-5.22.json`) were committed (`0f56603`) before any 5.22 code or measurement.
* A first candidate (`b6dfb882e34eb517`) failed three tests of its own suite and B0 (e): the Automatic setting had
  been put into the example that the fixture generators share, so regenerated fixtures differed from the stored ones
  (the stored files were never touched). It was corrected and every check run again on `f238e05a4e03243f`
  (BUILD-5.22.md, last section).
* Measurements on the development machine (4 logical processors, shared with other runs). Nothing on your PC.

## 2. What was built

* **Item 1** (`web/lib_wide.js`, `lib_river.js`, `lib_river_ui.js`, `worker.js`, `lib_dashboard.js`): `EM.chooseTrainer`
  (legacy, explicit, automatic, with the first failing condition as reason); the Trainer setting (Automatic, Default
  trainer, rbes; a study made before 5.22 shows "Default trainer (study made before 5.22)"); the line under it; the
  trainer in every result, the progress line, the saved configuration, the dashboard tile and export; an rbes spec
  carries `estimator: rbes` and the host derives its identifier as it has since 5.10; the page imports and hands over
  states under that identifier and refuses a state of the other trainer. No native trainer change.
* **Item 2** (`tools/eqtime522_long.hpp`, in `eqtime.exe` as `rbes-long`; the 5.13 spec files of seeds 5131-5140 and
  `reference513.txt`): plan, resumable units (64 s first), L1 self-check, analysis (ln-ratio, Student-t, the rule,
  a trend table beside the 5.13 ratios), runtime estimate, `--only64`, `--quick`.
* **Item 3** (`web/lib_pushfold.js`: `EM.positionNames`, `positionLabel`, `positionText`; used by `app.js`,
  `lib_dashboard.js`, `lib_river_ui.js`, `lib_study_ui.js`; `native/analytics.hpp` holds the same table).
* **Windows:** `validate_windows522.ps1` (every section of 5.21 plus "5.22") and the launchers, all written by
  `launchers/make_script522.py`.

## 3. Rules written before measuring, and their outcomes

| Rule (plan-5.22.json) | Outcome |
|---|---|
| B0: no trainer setting / no estimator key = the bytes of 5.21 | **holds**: every B0 check identical against 5.21 |
| Item 1, A1-A7 | implemented as written; tested in `v522.test.js` |
| Item 1, M1: rbes peak ≤ default + 300 MiB | **holds** (+2.5 MiB at most, 48 pairs) |
| Item 1, M1: projected peak at 2,048 MiB < 8 GiB, else no Automatic above the failing budget | **fails**: projected 10.6 GiB (both trainers reach 5.07 times the budget); **Automatic stops at 1,536 MiB** |
| Item 1, M2: rbes at the table limit where the default is not → no Automatic at that budget | **holds**: never (8 pairs reached it, both trainers each time) |
| Item 1, information: Detailed and Ranked | first pair only (rbes 10.0 GiB, default 6.5 GiB), then stopped to protect the other runs |
| Item 2: L1, L2, HOLDS, W | written; L1 passes here; the decision is made by your run |
| Item 3: names table, one function, display only, Chromium checks, straddle | **holds** in every check |

## 4. Item 2: the rule, the withdrawal rule, the runtime

* **HOLDS** at a budget: rbes better (the whole Bonferroni interval of the mean ln-ratio below 0) on at least 4 of
  the 6 WIDE games and worse on none.
* **Withdrawal (W):** rbes **worse** on any WIDE game at 64 s or at 256 s, or at the table limit where the default
  trainer is not, **withdraws the automatic choice in the next release**: Automatic goes back to the default trainer;
  rbes stays as an explicit setting; studies trained with rbes keep their trainer and states. No partial withdrawal.
* Neither: the choice stays; the lead is reported up to the longest budget at which it HOLDS.
* L1 must pass (12 values equal to the 5.13 Linux build) and each game and budget needs 18 of 20 valid seeds.
* **Runtime on your PC:** 76,800 s of training at 6 jobs = **about 3.6 hours** plus about 3 minutes of exact NashConv;
  the 64 s family alone **about 45 minutes**. Resumable.

## 5. Item 3: names before and after

| seats | 5.21 | 5.22 |
|---:|---|---|
| 3 | BTN, SB, BB | BTN, SB, BB |
| 4 | CO, BTN, SB, BB | CO, BTN, SB, BB |
| 5 | HJ, CO, BTN, SB, BB | HJ, CO, BTN, SB, BB |
| 6 | MP, HJ, CO, BTN, SB, BB | **UTG**, HJ, CO, BTN, SB, BB |
| 7 | UTG+1, MP, HJ, CO, BTN, SB, BB | UTG+1, MP, HJ, CO, BTN, SB, BB |
| 8 | UTG, UTG+1, MP, HJ, CO, BTN, SB, BB | unchanged |

## 6. Findings (they change no verdict)

* **Full traversal.** With the form's Automatic traversal, small native turn and river trees train with full
  traversal, where rbes does not apply; Automatic then keeps the default trainer and says so. Whether rbes should
  replace full traversal was never measured.
* **Memory above 224 MiB.** Both trainers reached up to 5.07 times the strategy budget; at 2,048 MiB that projects to
  about 10 GiB with either trainer, on a 16 GB PC. This is a property of 5.21 too; untested there.
* **Detailed groups:** a 2,048 MiB budget let both trainers grow far past 2 GiB, because the table budget counts the
  strategy rows, not the group-key dictionary.

## 7. Proven, tested, untested

* **Proven:** an rbes study's identifier is a deterministic function (FNV-1a and a 64-bit mix) that the page
  reproduces bit for bit (checked against the real host); nothing of 5.22 rewrites a name stored in an existing spec,
  fixture, library or saved study (the mapping is applied when shown; B0 compares the bytes).
* **Tested** on the development machine and, for the Windows programs, under Wine and on a hosted Windows runner:
  everything in VALIDATION-5.22.md.
* **Untested on your hardware:** all of 5.22 (and 5.11 to 5.21 beyond your 5.21 run); the item 2 comparison; memory
  above 224 MiB; Detailed and Ranked with rbes beyond one pair; the interface on Windows by hand. **Untested
  anywhere:** whether the rbes lead holds at 64 s and 256 s (that is what your run decides).

## 8. Decisions I made that are yours to overrule

1. **Automatic stops choosing rbes above 1,536 MiB** (M1 projection). An explicit rbes still trains there.
2. **Automatic keeps the default trainer with full traversal**, i.e. on small native turn and river trees with the
   form's Automatic traversal: rbes never applies there, and switching traversal automatically was not in the plan.
3. **A study made before 5.22 shows "Default trainer (study made before 5.22)"** instead of Automatic, so opening an
   old study never changes its trainer; choosing Automatic there is your decision per study.
4. **The fixture generators' shared example has no trainer**; only the form's new studies start on Automatic.
5. **Seven seats keep UTG+1, MP, HJ, CO, BTN, SB, BB.** You asked for six-max to change and eight-max to stay; seven
   seats was not named. Its first seat acts first and is named UTG+1 (the eight-max names minus UTG). If you want the
   first seat of every table to read UTG, seven seats would become UTG, MP, HJ, CO, BTN, SB, BB: one line of the table.
6. **`v514.test.js` was changed in one number** (the count of eqtime spec files, 413 to 474), because 5.22 adds the 61
   files of the 5.13 kit that item 2 needs.

## 9. What to run, and what to send back

1. `Run 5.11 to 5.22 validation.bat`, once (WINDOWS-TESTS-5.22.md). Send back **`EightMax-5.22-results.zip`** and the
   **overall exit status** it prints.
2. `Run 5.22 rbes long comparison.bat` (about 3.6 hours; or `... 64 s only.bat`, about 45 minutes). Send back from
   `rbes-long-results`: **`summary.txt`, `summary.json`, `raw.jsonl`, `plan.json`, `machine.txt`**.
