# EightMax 5.30: what to run on your PC

The 5.29 validation ran on your PC: 530 passed, 0 failed (PC-RESULTS-CHECK-5.30.md). 5.30 has run on Linux, under Wine
and on a hosted Windows runner (WINDOWS-CI-5.30.md, after delivery), but not on your PC.

**5.30 needs no long run on your PC.** Items 10 and 11 were measured on the development machine:
* item 10 is exact enumeration, with no solving;
* item 11 is 131 flop solves. They took 87 minutes there, 3 at a time, with other work running beside them.

Item 11 passed. Item 12, the extension to other pots, is a written proposal only (`EXTENSION-PROPOSAL-5.30.md`).
If you choose to go ahead with it, its long run would be a launcher for your PC in a later release.

The plan said so before anything was measured (`plan-5.30.json`). The one long run still open is the **5.29** three-way
kit.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.30 validation.bat`

It takes about 75 to 200 minutes and installs nothing. It runs inside the thread limit of 5.28: 12 of your 24
processors by default.

**What it runs:** the self-tests of `mwcli.exe`, then `source\tools\validate_windows530.ps1`. That script is every
section of 5.29 plus a new section **"5.30"** with four checks:
* `source\tools\kit530\flopset.json` is the fixed flop set of item 10, as measured:
  * two sets of 64 flops, with whole weights adding up to 22,100 each;
  * the two sets share no flop, and neither holds any of the 164 reference flops of 5.26;
  * its SHA-256 is the one this release measured with.
* No chart comes from it:
  * the chart libraries of 5.18, 5.19, 5.20 and 5.28 keep their bytes;
  * there is no other library;
  * the page carries no library 5.30.
* The 5.29 three-way kit is shipped unchanged, byte for byte.
* `plan-5.30.json`, `CONVERGENCE-5.30.md` and `WINDOWS-CI-5.29.md` are in the folder.

**Output:** **`EightMax-5.30-results.zip`** and the exit status (0 means every required check passed).

## Still open from 5.29 (required for the 5.29 verdict): `Run 5.29 three-way check on this PC.bat`

It is unchanged in this folder. If you have already started it in the 5.29 folder, finish it there: it resumes where it
stopped.
If you have not started it yet, you can run it from either folder. In the 5.30 folder it uses the 5.30 `mwcli.exe`,
which is built from the 5.29 source; only the build identifier differs.
* **How long:** about 10 to 20 hours at the default thread limit.
* **Resumable:** you can stop it and start it again at any time.
* **Send back:** `EightMax-5.29-pc-results.zip`. It decides items 7 to 9 of 5.29 (C7, F8, H8, S9).

The details are in WINDOWS-TESTS-5.29.md, which is in this folder.

## Still available (optional)

The kits of 5.23 to 5.27 run on the 5.30 build inside the thread limit. Their verdicts are already in; running them
again decides nothing new.

## What to send back

* `EightMax-5.30-results.zip` and the exit status of step 1;
* when it is done: `EightMax-5.29-pc-results.zip` and its exit status.
