# EightMax 5.33: what to run on your PC

Filed so far:

* your Stage A results (`release-5.32/pc-results/EightMax-5.32-stageA-results.zip`, byte for byte), recomputed here
  (CONVERGENCE-5.33.md, step 1);
* your 5.32 validation results (545 passed, 0 failed).

5.33 itself has not run on your PC. Whether the 5.33 hosted Windows run passed is recorded in WINDOWS-CI-5.33.md, written
after delivery.

**Your PC is running "Run 5.32 three-way test on this PC.bat" (about 16 hours).** Let it finish. Nothing of 5.33 needs to
run while it does, and the two 5.33 launchers refuse to start while it runs. Extract 5.33 into a **new, empty folder**;
the 5.32 folder stays as it is.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required, AFTER the 5.32 three-way test has finished): `Run 5.11 to 5.33 validation.bat`

This one launcher covers 5.11 to 5.33. It takes about 75 to 200 minutes, installs nothing, and runs inside the thread
limit.

**It may not run while the three-way test runs.** At its start it lists the running programs (Win32_Process). If Stage A
or the three-way test of 5.32, or round 2 of 5.33, is running, it refuses, in any folder. It prints:

> REFUSED: The validation of 5.11 to 5.33 does not run while the three-way test of 5.32 runs (process …)

Then it says why, runs nothing, and exits with status 3. Start it again once that run has finished.

**Why it is refused.** The three-way test uses 6 solves × 2 threads and up to about 6 GB for 16 hours. The validation
runs the self-tests and trains studies on the same processors, with up to several GB of its own. Together they could run
out of memory and end the three-way test, and both would be slowed.

**What it runs:** the self-tests of `mwcli.exe`, then `source\tools\validate_windows533.ps1`. That script holds every
section of 5.32, plus a new section **"5.33"** with seven checks:

* **The library** `source\web\lib_deeplib531.js` of pf-5.31-fs-v1 is the one this release measured (its SHA-256). It is
  six-max 25 bb only, has 8 pots, is not shown first, and is on the page.
* **The other chart libraries** (5.18, 5.19, 5.20, 5.28) keep their bytes, and no other library is shipped.
* **The round-2 kit** matches its manifest: 7 pots, flopset-5.32-v1.
* **The lock.** A test lock held as the three-way test holds it makes round 2 refuse (exit 3) and name the holder. Once
  the lock is released, round 2 starts. This is tried with two PowerShell processes.
* **The busy check.** A stand-in process whose command line names the three-way test's runner is started. The check must
  refuse (exit 3) and name it. Once the stand-in is stopped, the check must let the caller go on. The check also
  confirms that the validation launcher runs it.
* **Unchanged:** the Stage A and three-way kits of 5.32, their runners and their launchers, byte for byte.
* **Files:** `plan-5.33.json`, `CONVERGENCE-5.33.md` and `WINDOWS-CI-5.32.md` are in the folder.

Three checks of the sections "5.30" to "5.32" said that the page holds no other chart library. They now allow exactly
this one, at its SHA-256.

**Send back:** **`EightMax-5.33-results.zip`** and the exit status (0 means every required check passed).

## Step 2 (required, AFTER the 5.32 three-way test has finished): `Run 5.33 round 2 on this PC.bat`

* **What it does:** round 2 of the chart pf-5.31-fs-v1, which rule F4 called. It solves the 7 corrected heads-up pots of
  six-max 25 bb again, at the ranges of the round-1 chart, each on the 64 + 64 flops of flopset-5.32-v1: 896 flop
  solves, with the same flop solver as Stage A, unchanged. The chart R2 and rule F4 are then worked out here, from the
  zip.
* **How long: an ESTIMATE of about 4.4 hours, between about 3 and 8 hours** at 6 solves at a time, one thread each. It
  comes from your own Stage A seconds for the same pots. The ranges differ, so solves may take longer or shorter. After
  its first 6 solves, the window prints an estimate from this run's own times, and a new one after every solve.
* **Memory:** about 0.75 GB a solve, up to about 4.5 GB.
* **Resumable.** Close the window whenever you need the PC, then start the launcher again; it goes on where it stopped.
  Its results zip is written whenever it stops, after every pot and every 30 minutes.
* **It refuses to start** while Stage A or the three-way test of 5.32 runs, in any folder (the busy check), and while
  the lock of the folder is held.
* **Send back this file:** **`EightMax-5.33-round2-results.zip`** (in the release folder), and the exit status.

**One thing the launchers cannot stop.** The 5.32 launchers are shipped unchanged, and they only know the lock of their
own folder. While round 2 runs in the 5.33 folder, do not start the 5.32 three-way test or Stage A from the **5.32
folder**: those would not be refused. Started from the 5.33 folder, they are refused (exit 3) by the shared lock.

## Optional

`-Quick` on round 2 (from a console: `"Run 5.33 round 2 on this PC.bat" -Quick`) runs the first 6 solves of pot 1. It
takes a few minutes and decides nothing.

## What to send back

1. `EightMax-5.32-threeway-results.zip` and its exit status, when the three-way test has finished;
2. `EightMax-5.33-results.zip` and the exit status of step 1;
3. `EightMax-5.33-round2-results.zip` and the exit status of step 2.
