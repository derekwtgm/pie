# EightMax 5.28: what to run on your PC

5.27 ran on your PC: 520 passed, 0 failed (PC-RESULTS-CHECK-5.28.md). 5.28 has run on Linux, under Wine and on a hosted
Windows runner (WINDOWS-CI-5.28.md, after delivery), but not on your PC. **5.28 needs no long run on your PC:** its one
measurement (the held-out 3-bet pot of item 3) ran on the development machine.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It adds one exclusion for each of the four programs, restores a quarantined one, and checks each
against `SHA256SUMS.txt`. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.28 validation.bat`

About 75 to 200 minutes; installs nothing.
* **Thread limit:** it starts itself inside the thread limit (by default half of the logical processors, 12 on your
  PC), so it may take a little longer than the 5.27 launcher.
* **What it runs:** the self-tests of `mwcli.exe`, then `source\tools\validate_windows528.ps1`, which is every section
  of 5.27 plus a new section **"5.28"** with five checks:
  * `mwcli.exe` trains the raked heads-up flop study made by the page with rbes
    (`validation\5.28\windows\rf\rbes.json`, 20,000 updates, 512 MiB);
  * the page carries the trainer rule `trainer-rule-5.28-v1`, the chart model `cash-5.28-pt-v1` and its library;
  * the chart libraries of 5.18, 5.19 and 5.20 keep their bytes, and library 5.28 has the hash of this build;
  * the thread limit:
    * `EIGHTMAX_THREADS=2`, `all` and a bad value (refused with a reason);
    * a program started inside a limit of 1 runs on 1 processor;
    * `threadlimit.ps1` prints the mask and the job count;
  * `plan-5.28.json`, `CONVERGENCE-5.28.md` and `WINDOWS-CI-5.27.md` are in the folder.
* **Output:** it packs every report into **`EightMax-5.28-results.zip`** and prints the exit status (0 = every required
  check passed).

## The thread limit (new in 5.28)

Every long launcher now uses at most half of the logical processors by default (12 of 24 on your i7-13700F):
* the PC kits of 5.23 to 5.27;
* the eqtime.exe comparisons of 5.14 and 5.22;
* the validation launcher.

The limit is set as a processor affinity, which every program the launcher starts inherits. To change it:

| How | Example | Applies to |
|---|---|---|
| command line | `"Run 5.27 cash checks on this PC.bat" -Threads 8` or `-Threads all` | the launchers that start a PowerShell kit (5.23, 5.25, 5.26, 5.27) |
| environment variable | `set EIGHTMAX_THREADS=16` before starting a launcher | every long launcher |
| file | a file `threads.txt` in the release folder with one line: `16` or `all` | every long launcher |

* **Order:** the command line, then `EIGHTMAX_THREADS`, then `threads.txt`, then half.
* **What it changes:** how many solves run at once and which processors they use, not what is computed. On Linux the
  5.27 kit gave identical results with a limit of 2 and without one (VALIDATION-5.28.md).
* **Untested:** whether the default stops the restarts your PC had under full load. That depends on its cooling and
  power limit. With your reduced power limit, `-Threads all` is the 5.27 behaviour.

## Still available (optional)

* `Run 5.26 preflop fit on this PC.bat`, `Run 5.25 rbes uniform check.bat` and `Run 5.27 cash checks on this PC.bat`
  run on the 5.28 build, now inside the thread limit.
* Their verdicts are already in (PC-RESULTS-CHECK-5.28.md, PC-RESULTS-5.27.md); running them again decides nothing
  new.

## What to send back

* `EightMax-5.28-results.zip` and the exit status of step 1.
