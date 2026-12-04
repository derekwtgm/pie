# EightMax 5.26: what to run on your PC

5.25 passed on your PC (511 passed, 0 failed). 5.26 has run on Linux, under Wine and on a hosted Windows runner
(WINDOWS-CI-5.26.md), but not on your PC.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

This is unchanged from 5.24. It adds one exclusion for each of the four programs, restores a quarantined one, and
checks each against `SHA256SUMS.txt`. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.26 validation.bat`

It takes about 75 to 175 minutes and installs nothing. It runs the self-tests of `mwcli.exe`, then
`source\tools\validate_windows526.ps1`: every section of 5.25, plus the section **"5.26"**, which checks four things:

* the page carries the read-only three-way estimate of the preflop charts;
* the chart libraries of 5.18, 5.19 and 5.20 keep their bytes (the 5.18 charts stay first);
* the PC kit of items 9 and 10 is complete and pins Node.js by its SHA-256;
* `plan-5.26.json`, `CONVERGENCE-5.26.md` and `WINDOWS-CI-5.25.md` are in the folder.

It packs every report into **`EightMax-5.26-results.zip`** and prints the exit status (0 = every required check passed).

## Step 2: `Run 5.26 preflop fit on this PC.bat`

This is the one 5.26 verdict that waits for your PC: item 10, three-way values against a solve.

* **What it solves:** six-max 25 bb, HJ opens, SB and BB call. The pot is solved on 24 flops, three at a time (never
  more than six), using every processor thread.
* **Time and memory:** about 2 to 4 hours, estimated from the development machine and not measured on your PC; up to
  about 6 GB of memory. Close other heavy programs while it runs.
* **Resumable:** close the window at any time, then run the launcher again and it continues where it stopped.
* **Node.js:** it needs Node.js 18 or later. If none is installed, it downloads the official Node.js 22.23.5 once
  from nodejs.org (about 33 MB) into `source\tools\kit526\node`. It uses that download only if its SHA-256 is
  `4a191082e9706866830379d577d2cc8a50c776fcd9436a8d061b063ed0d9a0e3`, the value nodejs.org publishes.
* **Item 9 is not part of it:** the benchmark of 5.26 failed its held-out rule, so the extension does not start.

When it ends it writes **`EightMax-5.26-pc-results.zip`**. That is the only file to send back from this step; the
large training states are left out of it.

## Still available from 5.25 (optional)

`Run 5.25 rbes uniform check.bat` now also accepts the 5.26 build. If you want the pending 5.25 verdict on the
uniform-weighting candidate, run it after step 2 and send back the five files it names.

## What to send back

* `EightMax-5.26-results.zip` and the exit status of step 1.
* `EightMax-5.26-pc-results.zip` from step 2.
