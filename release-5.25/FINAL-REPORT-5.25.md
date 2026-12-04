# EightMax 5.25: final report

5.25 is a new build (`4479fa8a974291e7`). Repairs and measurements; **no change to training**. The engine, the
desktop host, mwcli and every format keep their 5.24 source byte for byte; eqtime gains two runner modes for the
measurements; the page gains BB in the First in row. Your studies, fixtures, states and checkpoints keep their bytes
and their trainer. No new format or rule identifier; the candidate rbes-5.25-uniform is named but not offered.
Phase 9 and cash games are back in scope: 5.26 (Phase 9) and 5.27 (cash repairs) start when you say "continue".

## The six items, by the rules written before the runs (plan-5.25.json, four amendments)

| item | result |
|---|---|
| 1. C1(d) by A1 to A3 | **20 of 20 runs pass** (the old check: 13 of 20) |
| 2. rbes blow-ups on rg-river3 | reproduced bit for bit (9 of 9); described: transient excursions of one seat's gain after roughly 60 to 130 million deals, on control seeds too; **no cause stated** (uniform weighting removes them but is 1.5 to 2.0 times worse on the control seeds); candidate **not offered**; fix rule part 1 met here, part 2 **waits for your PC** |
| 3. rbes with Compact and Detailed groups | only flop starts accept rbes with groups; Detailed better in 3 of 4 cells, Compact no difference; by rule G **no candidate**, Automatic unchanged; rbes worse nowhere, so nothing is closed |
| 4. Detailed memory | flop3-kings peaks 2,210 MiB (default) and 3,426 MiB (rbes), not 6.5 and 10.0 GiB; two preflop fixtures with Detailed 10.2 and 7.1 GiB; notes of 5.21 and 5.22 corrected; no limit changes |
| 5. BB in the First in row | shown last, disabled, "BB wins if everyone folds"; BB's range after the SB raises at 6-max and 8-max; seven-handed names unchanged |
| 6. Housekeeping | `WINDOWS-CI-5.24.md`; `DEFENDER-REPORT-5.25.md` (steps for reporting the false positive to Microsoft) |

## Proven (holds by construction or by exact comparison)

* **Nothing that existed behaves differently.** Every source file outside the listed changes is the 5.24 file (1,050
  files), and every comparison of B0 against the rebuilt 5.24 programs is identical: 225 configurations and 1,782
  training runs, 224 fixtures, 4 heads-up cores, 26 regenerated fixtures, 119 JavaScript spots, 24 continued
  trainings, and eqtime's 5.22 self-check (12 of 12).
* **The blow-ups are not your PC.** At your PC's deal counts the development machine gives your PC's NashConv bit for
  bit on 9 of 9 runs; training at a fixed deal count is deterministic.
* **The build is reproducible:** 9 of 9 artifacts identical in two more builds.

## Tested here (development machine, Wine, hosted Windows runner)

* Items 1 to 4: the measurements of CONVERGENCE-5.25.md, sections 1 to 4. Statistical results (item 3 intervals,
  item 2 ratios) are measurements on this machine's processor, not proofs.
* All seventeen `mwcli` self-tests pass. The regression suite: 883 results, 880 passed, **0 failed**, 3 skipped (root,
  no OpenCL device, no PowerShell). The intermittent C1(d) failure of 5.22 to 5.24 is gone: it now checks the
  agreement rules.
* The page in Chromium (13 of 13 checks), the Windows programs under Wine while packaging.
* The hosted Windows runner ran the delivered archive, the validation launcher and the quick forms of both 5.25 kits:
  `WINDOWS-CI-5.25.md`, beside the archive.
* **Not run:** the Windows script with PowerShell on Linux (PowerShell could not be installed here), and the Defender
  tool's `-CheckOnly` while packaging; both ran only on the hosted runner.

## Untested on your hardware

* Everything on your PC: Windows 11, i7-13700F, 16 GB, RTX 4060 Ti. Neither 5.24 nor 5.25 has run there.
* **The one verdict that waits for your PC:** part 2 of the fix rule of item 2 (`Run 5.25 rbes uniform check.bat`,
  about 1.5 hours, at most six runs at a time). Until it runs, rbes-5.25-uniform is not offered.
* `Run 5.25 grouped rbes comparison.bat` (about 2 hours) is information only: by rule G no grouping is a candidate,
  so it cannot change Automatic.

## What to run

WINDOWS-TESTS-5.25.md: `Allow EightMax programs in Defender.bat` if Defender removes or blocks a program, then
`Run 5.11 to 5.25 validation.bat` (send back `EightMax-5.25-results.zip` and the exit status); optionally the uniform
check, then the grouped comparison (send back the five files each names).

No percentage of GTO is stated anywhere in this release.
