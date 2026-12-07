# EightMax 5.29: what to run on your PC

5.28 ran on your PC: 525 passed, 0 failed (PC-RESULTS-CHECK-5.29.md). 5.29 has run on Linux, under Wine and on a
hosted Windows runner (WINDOWS-CI-5.29.md, after delivery), but not on your PC. **5.29 needs one long run on your PC:**
the three-way measurement of items 7 to 9 (256 flop solves, about 10 to 20 hours, resumable). Its verdicts are
computed on your PC by rules written before anything was solved (`plan-5.29.json`; amendment 1 sets the budget).

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.29 validation.bat`

About 75 to 200 minutes; installs nothing; runs inside the thread limit of 5.28 (12 of your 24 processors by default).
* **What it runs:** the self-tests of `mwcli.exe`, then `source\tools\validate_windows529.ps1`, which is every section
  of 5.28 plus a new section **"5.29"** with five checks:
  * `mwcli.exe` trains one three-way flop of the 5.29 kit (`validation\5.29\windows\three\spec.json`: CO raises, SB
    and BB call, six-max 25 bb, at 64,000 deals), on 1 and on 2 threads to the same state, and gives the per-hand
    values of the small blind;
  * the page carries the chart model `pf-5.29-3w-v1` and no library 5.29 (the 5.18 charts stay first);
  * the chart libraries of 5.18, 5.19, 5.20 and 5.28 keep their bytes;
  * the PC kit of items 7 to 9 is complete (the 64 flops of the plan) and pins Node.js by SHA-256;
  * `plan-5.29.json`, `CONVERGENCE-5.29.md` and `WINDOWS-CI-5.28.md` are in the folder.
* **Output:** **`EightMax-5.29-results.zip`** and the exit status (0 = every required check passed).

## Step 2 (required for the verdict): `Run 5.29 three-way check on this PC.bat`

* **What it does:** eight three-way pots of the shipped 5.18 charts, each on 32 flops: 256 flop solves of the native
  multiway engine (100 million sampled deals each, with a saved half at 50 million: plan amendment 1), then the
  per-hand values of the first player to act after the flop. At the end it applies the rules of the plan and writes the verdicts:
  * **C7:** is the estimate's error consistent across the eight pots?
  * **P29:** the new model at first3 = 0 is the 5.18 model (computed again on your PC);
  * **F8 and H8:** only if C7 holds: one correction fitted on four pots, then tested on the other four;
  * **S9:** which library is shown first, and whether SB three-way calls in the 5.18 charts are too wide.
* **How long:** about 10 to 20 hours at the default thread limit.
  * **Where that comes from:** your PC's three-way solves of 5.26 (100 million deals of a flop on one thread, then its
    values: about 24 minutes a flop), with 2 threads a solve. It is not measured for this run.
  * **While it runs:** the window prints a measured estimate after every finished flop.
  * **You do not need to run it in one go:** close the window when you need the PC, and start the launcher again later.
* **Processors:** 6 flop solves at a time, 2 threads each, so 12 processors are busy (the default limit).
  * The per-deal action streams of amendment 1 let a solve use its threads; its result is the same for any number of
    threads.
  * With a limit below 12, fewer solves run at once and the run takes longer: at 8, 4 at a time, about 15 to 30 hours.
* **Memory:** about 0.4 to 1 GB a solve (development machine; at 100 million deals the largest solve measured peaked
  at 944 MiB), so up to about 6 GB in all.
* **Disk:** up to about 4 GB free while it runs. Each solve keeps two training states of about 0.2 to 0.35 GB until
  its values are taken, then deletes them.
* **Resumable:** close the window at any time and run the launcher again. Every finished flop is kept; a flop that was
  cut off is solved again.
* **Node.js:** the one on your PATH if it is version 18 or later; otherwise the official Node.js 22.23.5 is downloaded
  once (about 33 MB) and used only if its SHA-256 matches.
* **Output:** **`EightMax-5.29-pc-results.zip`** beside the launcher (the per-hand values, the logs, the report; not the
  training states). The window also prints the verdicts and `summary.txt`.
* **If your PC restarts:** run the launcher again. It goes on from the last finished flop; a flop that was cut off
  resumes from its saved half when it has one. A smaller number in `threads.txt` (for example 8, which runs 4 solves
  at a time) lowers the load.

## Still available (optional)

The kits of 5.23 to 5.27 run on the 5.29 build inside the thread limit. Their verdicts are already in; running them again
decides nothing new.

## What to send back

* `EightMax-5.29-results.zip` and the exit status of step 1;
* `EightMax-5.29-pc-results.zip` and the exit status of step 2.
