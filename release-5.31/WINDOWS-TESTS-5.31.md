# EightMax 5.31: what to run on your PC

The 5.29 validation ran on your PC: 530 passed, 0 failed (PC-RESULTS-CHECK-5.30.md). Neither 5.30 nor 5.31 has run on
your PC yet. The hosted Windows run of 5.30 never started (WINDOWS-CI-5.30.md). Whether the 5.31 one ran is in
WINDOWS-CI-5.31.md, written after delivery.

**5.31 needs no long run on your PC.** Everything it measured ran on the development machine:
* items 1 to 3 are exact enumeration from stored equities, with no solving;
* item 4 is 131 flop solves, 3 at a time.

The plan said so before anything was measured (`plan-5.31.json`). The one long run still open is the **5.29** three-way
kit. You are running it now; this release ships it byte for byte, so its result stays valid.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.31 validation.bat`

This one launcher covers 5.11 to 5.31, so it also stands in for the 5.30 launcher you have not run. It takes about 75
to 200 minutes and installs nothing. It runs inside the thread limit of 5.28: 12 of your 24 processors by default.

**Best run after the 5.29 three-way check has finished, or while it is stopped** (it resumes where it stopped). Each
takes 12 processors by default, so running both at once slows both. Nothing in either depends on the other.

**What it runs:** the self-tests of `mwcli.exe`, then `source\tools\validate_windows531.ps1`. That script is every
section of 5.30 (so every check of 5.11 to 5.30, the section "5.30" included) plus a new section **"5.31"** with four
checks:
* `source\tools\kit531\flopset.json` is the stratified flop set of item 1, as measured:
  * two sets of 64 flops: 11 paired, 3 monotone, 30 two-tone and 20 rainbow;
  * each flop's stratum is that of its texture;
  * each stratum's weights add up to its raw weight (3,796, 1,144, 10,296 and 6,864), 22,100 in all;
  * the two sets share no flop, and neither holds any of the 164 reference flops of 5.26;
  * its SHA-256 is the one this release measured with.
* No chart comes from it:
  * the chart libraries of 5.18, 5.19, 5.20 and 5.28 keep their bytes;
  * there is no other library;
  * the page carries no library 5.31.
* `flopset-5.30-v1`, `tools\pf530.js` and the 5.29 three-way kit are shipped unchanged, byte for byte.
* `plan-5.31.json`, `CONVERGENCE-5.31.md` and `WINDOWS-CI-5.30.md` are in the folder.

**Output:** **`EightMax-5.31-results.zip`** and the exit status (0 means every required check passed).

## Still open from 5.29 (required for the 5.29 verdict): `Run 5.29 three-way check on this PC.bat`

Keep it running in the folder where you started it. It resumes where it stopped.
* The copy in this folder is byte for byte the one of 5.29 (checked by the section "5.31" and by B0).
* **Send back:** `EightMax-5.29-pc-results.zip` and its exit status. It decides items 7 to 9 of 5.29 (C7, F8, H8, S9).

## Still available (optional)

The kits of 5.23 to 5.27 run on the 5.31 build inside the thread limit. Their verdicts are already in; running them
again decides nothing new.

## What to send back

* `EightMax-5.31-results.zip` and the exit status of step 1;
* when it is done: `EightMax-5.29-pc-results.zip` and its exit status.
