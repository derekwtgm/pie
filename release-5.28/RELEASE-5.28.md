# EightMax 5.28

5.28 succeeds 5.27 (build `d3f1902d4b844639`): records, decisions and housekeeping.

* **No program changes:** mwcli, the hosts and eqtime keep their 5.27 source. Only their build identifier differs.
* **Saved files keep their bytes and their trainer:** existing studies, fixtures, states, checkpoints and chart
  libraries. Nothing old is refused.
* **What changes:** the page decides two things differently (items 2 and 3), and the long launchers on your PC run
  inside a thread limit (item 5).

The rules were written before any measurement (`plan-5.28.json`, in this folder and in `release-5.28/`). Amendment 1
(where the trainer rule identifier is recorded) and amendment 2 (`-Threads N` on the command line) change no
measurement and no threshold.

## 1. Your PC results after 5.27 (item 1)

Each was recomputed from its raw files by its own rule (PC-RESULTS-CHECK-5.28.md):

| Result | Verdict |
|---|---|
| 5.27 validation | 520 passed, 0 failed, every gate passed |
| 5.26 three-way pot | WORSE THAN HEADS-UP |
| 5.25 rbes-5.25-uniform | PART 2 NOT MET |

Each matches the verdict its tool printed on your PC. The files are filed in the release folders where their records
expect them.

## 2. Automatic chooses rbes for raked flop studies (item 2)

* **New rule** `trainer-rule-5.28-v1`: Automatic chooses rbes for a raked heads-up flop study with Exact cards (native
  engine, Wide ranges with external sampling, at least 10 hands a seat, at most 2,048 MiB).
* **Evidence:** 5.27 item 14. On the raked flop, rbes reached a lower exact NashConv than the default trainer at every
  equal time and every equal number of deals measured, in all five seeds, on your PC too.
* **Where it shows:** the reason appears in the form, progress, results and the saved configuration.
* **Overrides:** an explicit "Default trainer" always overrides. An explicit "rbes" is now accepted with a rake (marked
  "not validated" outside the measured scope). A straddle still refuses rbes.
* **Saved studies:** a raked study saved by 5.22 to 5.27 keeps the default trainer it chose, so its states still load.

## 3. Rake factor by pot type: cash-5.28-pt-v1 and library 5.28 (item 3)

| Pot type | Factor | Why |
|---|---:|---|
| limped | 2.4 | 5.27 measured 2.561, UNRESOLVED (every flop stopped at the iteration limit): kept at the table value |
| single-raised | 2.4 | CONSISTENT in 5.27 |
| 3-bet | **1.856** | measured 1.856 [1.825, 1.883] in 5.27 |
| 4-bet and more | 2.4 | not measured; these pots are capped at 3 bb with either factor |

* **New model and library:** the model has its own identifier and its own library file (`lib_deeplib528.js`, 8
  charts: 6 and 8 seats, 100 to 250 bb). Every chart is solved to the 5.20 stop rule (packed exploitability at most
  0.002 bb).
* **Byte check:** with every factor 2.4 the model trains to the bytes of cash-5.20-v1.
* **Which library is shown first (rule R3_first, written before):**
  * **The test:** a held-out 3-bet pot, CO open, BTN 3-bet, CO call.
  * **Result:** g = 1.855 [1.817, 1.897], inside [1.656, 2.056].
  * **So:** library 5.28 is shown first. Library 5.20 is one click away in the new "Library" row of the Cash charts.
* **What changes in the charts (6 seats, 100 bb):**
  * openers call 3-bets 1.5 to 4.2 points more often and 4-bet up to 1.9 points less;
  * the small blind raises 2.5 points more often first in and limps 3.1 less.

## 4. Straddled charts stay as they are (item 4)

cash-5.28-pt-v1 refuses a straddle. A straddled custom chart is built with cash-5.20-v1 and trains to the bytes of 5.27
(B0). The big blind's call of a straddle is not added.

## 5. Thread limit for long runs on your PC (item 5)

* **Default:** every long launcher uses at most half of the logical processors (12 on your i7-13700F). This covers the
  PC kits of 5.23 to 5.27, the eqtime.exe comparisons and the validation launcher.
* **How to change it:** `-Threads N` (or `-Threads all`) on a kit launcher's command line, `EIGHTMAX_THREADS`, or a
  `threads.txt` in the release folder, in that order.
* **How it works:** the limit is a processor affinity that every program started inherits. The kits size how many
  solves run at once from it.
* **What it changes:** not what is computed. On Linux the 5.27 kit gave identical results with a limit of 2 and
  without one.
* **Untested:** whether half stops the restarts your PC had.

## 6. The release 2.9 workflow is removed (item 6)

`.github/workflows/windows.yml` at the repository root failed on 100 of its last 100 runs: its Linux test host was built
on the Windows runner, whose MinGW lost `-ldl` around 2026-11-18. It tested the 2.9 tree, which no release uses. Each
release from 5.11 has its own workflow. The file of the same name inside the release tree is a different file and is
kept.

## Files

New:
* `web/lib_deeplib528.js`;
* `tools/gen_deep528.js`, `tools/cash_ui528.js`, `tools/threadlimit-lib.ps1`, `tools/threadlimit.ps1`,
  `tools/validate_windows528.ps1`;
* `tests/v528.test.js`;
* "Run 5.11 to 5.28 validation.bat" and `launchers/make_script528.py`;
* `validation/5.28/`.

Changed: `web/app.js`, `web/lib_deep.js`, `web/lib_wide.js`, `web/lib_river.js`, `web/lib_river_ui.js`, the kits of
5.23 to 5.27, `tools/pc527.js`, `tools/pf526.js`, and the long launchers. Details are in BUILD-5.28.md.

No percentage of GTO is stated.
