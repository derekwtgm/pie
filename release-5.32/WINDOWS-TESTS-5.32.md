# EightMax 5.32: what to run on your PC

Your 5.29 three-way results are filed and used here (`release-5.29/pc-results/`, byte for byte): C7 was NOT CONSISTENT.
Neither 5.30, 5.31 nor 5.32 has run on your PC yet. Your 5.31 validation results are not in yet; they will be filed when
you send them. Whether the 5.32 hosted Windows run passed is in WINDOWS-CI-5.32.md, written after delivery.

**5.32 asks for two long runs on your PC, one after the other: Stage A first, then the three-way test.** They cannot
run at the same time: each refuses to start while the other runs. The thread limit of 5.28 applies to both: 12 of your
24 processors by default.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.32 validation.bat`

This one launcher covers 5.11 to 5.32. It also stands in for the 5.30 and 5.31 launchers. It takes about 75 to 200
minutes, installs nothing, and runs inside the thread limit.

**What it runs:** the self-tests of `mwcli.exe`, then `source\tools\validate_windows532.ps1`. That script is every
section of 5.31 (so every check of 5.11 to 5.31) plus a new section **"5.32"** with seven checks:
* **The flop set:** `source\tools\kit532\flopset.json` is flopset-5.32-v1 as measured:
  * two disjoint sets of 64 flops;
  * each stratum (texture by high card) at its allocation and its raw weight, 22,100 in all;
  * none of the 164 reference flops;
  * its SHA-256.
* **The Stage A kit** matches its manifest and runs on the set decision D532 kept (flopset-5.32-v1), at the 7 pots.
* **The three-way test kit** matches its manifest: 8 pots, 32 flops, the fit of pf-5.32-3r-v1.
* **The lock:** two PowerShell processes are started against a test lock. The second must be refused (exit 3) while
  the first holds it, and must start once it is released.
* **No chart comes from 5.32:** the chart libraries keep their bytes, and the page carries nothing of 5.32.
* **Unchanged:** flopset-5.30-v1, flopset-5.31-v1, `pf530.js`, `pf531.js` and the 5.29 kit, byte for byte.
* **Files:** `plan-5.32.json`, `CONVERGENCE-5.32.md` and `WINDOWS-CI-5.31.md` are in the folder.

**Send back:** **`EightMax-5.32-results.zip`** and the exit status (0 means every required check passed).

## Step 2 (required, run FIRST of the two long runs): `Run 5.32 Stage A on this PC.bat`

* **What it does:**
  * 7 heads-up pots of six-max 25 bb, most frequent first;
  * each on the 128 flops of flopset-5.32-v1 and the 164 reference flops: 2,044 flop solves;
  * then rule F1 on each pot, and the stop rule (fewer than three pots passing: the line of work stops).
* **How long: an ESTIMATE of about 8.5 hours, between about 6 and 13 hours** (6 solves at a time, one thread each).
  * It comes from the development machine's times; it is not measured on your PC.
  * After its first 6 solves the window prints an estimate from your PC's own times, then a new one after every solve.
* **Memory:** about 0.75 GB a solve, up to about 4.5 GB.
* **You do not need to run it in one go.** Close the window when you need the PC and start the launcher again later; it
  goes on where it stopped.
* **Its results zip is written whenever it stops:** at the end, after every pot, every 30 minutes, and when you close
  the window. It holds the raw num and den of every solve, so every verdict is recomputed on the development machine.
* **Send back this file:** **`EightMax-5.32-stageA-results.zip`** (in the release folder), and the exit status.

## Step 3 (required, after step 2 has finished): `Run 5.32 three-way test on this PC.bat`

* **What it does:**
  * eight NEW three-way pots of the shipped 5.18 charts (all four charts, SB and BB roles), each on 32 new flops;
  * 256 solves of the native engine at 100 million deals, the method of 5.29;
  * then rule H532: is the correction pf-5.32-3r-v1, fitted on your 5.29 results, nearer the solved shares than the
    5.18 estimate, with no role made worse?
* **How long: an ESTIMATE of about 16 hours, between about 14 and 21 hours** at 12 threads (6 solves at a time, 2
  threads each). It comes from your own 5.29 run of the same size (15.9 hours); not measured for these pots.
* **Memory:** about 0.4 to 1 GB a solve, up to about 6 GB in all. Disk: up to about 4 GB free.
* **Resumable** like step 2.
* **Send back this file:** **`EightMax-5.32-threeway-results.zip`** (in the release folder), and the exit status.

**If you start one long launcher while the other runs,** it prints "REFUSED: the other 5.32 launcher is running" and
stops with exit status 3. Nothing is touched. Start it again after the other has finished or was closed.

## Optional

`-Quick` on either long launcher (from a console: `"Run 5.32 Stage A on this PC.bat" -Quick`) runs a few minutes and
decides nothing.

## What to send back

1. `EightMax-5.32-results.zip` and the exit status of step 1;
2. `EightMax-5.32-stageA-results.zip` and the exit status of step 2;
3. `EightMax-5.32-threeway-results.zip` and the exit status of step 3;
4. your 5.31 validation results (`EightMax-5.31-results.zip`), if you ran it.
