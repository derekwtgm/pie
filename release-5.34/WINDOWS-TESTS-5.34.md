# EightMax 5.34: what to run on your PC

Filed so far:

* your 5.33 validation results (`release-5.33/pc-results/EightMax-5.33-results.zip`, byte for byte): 552 passed, 0
  failed, 0 skipped, 0 untested, build `c120f595c7f7c533` (`CHECK-5.33-results.md`);
* your round 2 of 5.33 (`release-5.33/pc-results/EightMax-5.33-round2-results.zip`, byte for byte): COMPLETE, 896 of
  896 solves (`CHECK-5.33-round2-results.md`). These are the set values that G534 needs.

5.34 itself has not run on your PC. Whether the 5.34 hosted Windows run passed is recorded in WINDOWS-CI-5.34.md,
written after delivery.

**Round 2 of 5.33 has finished on your PC**, and its zip is filed. Extract 5.34 into a **new, empty folder**; the 5.33
folder stays as it is.

## Order

1. `Run 5.11 to 5.34 validation.bat` (step 1 below), in the 5.34 folder.
2. `Run 5.34 chart check on this PC.bat` (step 2 below), in the 5.34 folder, after step 1 has finished.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.34 validation.bat`

This one launcher covers 5.11 to 5.34. It takes about 75 to 200 minutes, installs nothing, and runs inside the thread
limit.

**It may not run while a long launcher runs.** At its start it lists the running programs (Win32_Process). It refuses, in any
folder, if any of these is running:

* Stage A or the three-way test of 5.32;
* round 2 of 5.33;
* the chart check of 5.34.

It prints:

> REFUSED: The validation of 5.11 to 5.34 does not run while round 2 of 5.33 runs (process …)

Then it says why, runs nothing, and exits with status 3. Start it again once that run has finished.

**What it runs:** the self-tests of `mwcli.exe`, then `source\tools\validate_windows534.ps1`. That script holds every
section of 5.33, plus a new section **"5.34"** with six checks:

* **The chart-check kit** `source\tools\kit534c` matches its manifest. It holds:
  * 8 pots: the 7 corrected pots of part 1, then UTG Raise 2, BB Call 1 for part 2;
  * the reference flops refset-5.34-v1 (164);
  * the flop set flopset-5.32-v1.
* **The fresh reference flops** are 164 distinct flops. None is a flop of the 5.26 reference or of flopset-5.32-v1.
* **The lock.** A test lock is held as round 2 of 5.33 holds it. The chart check must refuse (exit 3) and name the
  holder. Once the lock is released, the chart check must start. This is tried with two PowerShell processes.
* **The busy check.** A stand-in process is started whose command line names the chart check's runner. The check must
  refuse (exit 3) and name it. Once the stand-in is stopped, the check must let the caller go on. The check also
  confirms that the validation launcher runs it.
* **Unchanged, byte for byte:**
  * the round-2 kit of 5.33, its runner, lock, busy check and launcher;
  * the earlier tools the chart check uses (`pf519.js`, `pf526.js`, `pf530.js`, `pf532a.js`, `pf533.js`);
  * the library of pf-5.31-fs-v1.
* **Files:** `plan-5.34.json`, `CONVERGENCE-5.34.md` and `WINDOWS-CI-5.33.md` are in the folder.

**Send back:** **`EightMax-5.34-results.zip`** and the exit status (0 means every required check passed).

## Step 2 (required, AFTER step 1 has finished): `Run 5.34 chart check on this PC.bat`

* **What it does:**
  * **Part 1:** it solves the 7 corrected heads-up pots of six-max 25 bb at the ranges of the round-1 chart, on 164
    fresh random flops (1,148 solves). Check G534 then compares them here with the set values of your round-2 zip.
  * **Part 2:** the one retest of UTG Raise 2, BB Call 1: set 1, set 2 and the same 164 flops (292 solves).

  That is 1,440 solves, with the same flop solver as Stage A, unchanged. Nothing is decided on the PC: every verdict is
  computed here from the raw results.
* **How long: an ESTIMATE of about 6.4 hours, between about 5 and 12 hours**, at 6 solves at a time, one thread
  each.
  * The estimate comes from your own Stage A seconds for the same pots.
  * The development machine's first solves at these ranges give about 11.9 hours.
  * The ranges and flops differ from Stage A's, so solves may take longer or shorter.
  * After its first 6 solves, the window prints an estimate from this run's own times, and a new one after every solve.
* **Memory:** about 0.75 GB a solve, up to about 4.5 GB.
* **Resumable.** Close the window whenever you need the PC, then start the launcher again; it goes on where it stopped.
  Its results zip is written whenever it stops, after every pot and every 30 minutes.
* **It refuses to start** (exit 3, with the reason) in two cases:
  * while Stage A or the three-way test of 5.32, or round 2 of 5.33, runs, in any folder (the busy check);
  * while the lock of the folder is held.
* **Send back this file:** **`EightMax-5.34-chart-check-results.zip`** (in the release folder), and the exit status.

**One thing the launchers cannot stop.** The 5.33 round-2 launcher and the 5.32 launchers are shipped unchanged. They
do not know the chart check, and they only know the lock of their own folder. While the chart check runs in the 5.34
folder, do not start round 2 of 5.33, Stage A or the three-way test from the **5.33 or 5.32 folder**: those would not
be refused. Started from the 5.34 folder, they are refused (exit 3) by the shared lock. The older validation launchers
(up to `Run 5.11 to 5.33 validation.bat`) are not refused in any folder; use `Run 5.11 to 5.34 validation.bat`, which
is.

## Optional

`-Quick` on the chart check (from a console: `"Run 5.34 chart check on this PC.bat" -Quick`) runs the first 6 solves of
pot 1. It takes a few minutes and decides nothing.

## What to send back

1. `EightMax-5.34-results.zip` and the exit status of step 1;
2. `EightMax-5.34-chart-check-results.zip` and the exit status of step 2.

The exit status of round 2 was not sent with its zip. Its log ends with COMPLETE and every pot finished, so it should have
been 0. That is inferred, not seen.
