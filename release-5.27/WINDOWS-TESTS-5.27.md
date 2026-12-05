# EightMax 5.27: what to run on your PC

5.25 is the last release that ran on your PC (511 passed, 0 failed). 5.26 and 5.27 have run on Linux, under Wine and on
a hosted Windows runner (WINDOWS-CI-5.26.md, WINDOWS-CI-5.27.md), but not on your PC. Nothing in 5.27 depends on a
result from your PC; the verdicts that wait for it are listed at the end.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It adds one exclusion for each of the four programs, restores a quarantined one, and checks each
against `SHA256SUMS.txt`. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.27 validation.bat`

About 75 to 175 minutes; installs nothing. It runs the self-tests of `mwcli.exe`, then
`source\tools\validate_windows527.ps1`: every section of 5.26, plus the section **"5.27"**, which checks five things:

* `mwcli.exe` refuses a raked three-seat river study with unequal earlier contributions written without them
  (`validation\5.27\windows\i16\old.json`) with the reason, writes no state, and trains the same study written by 5.27;
* the page writes the earlier contributions (`potInputs`) and carries the measurement model `cash-5.27-sl-v1`;
* the chart libraries of 5.18, 5.19 and 5.20 keep their bytes;
* the PC kit of step 2 is complete and pins Node.js by its SHA-256;
* `plan-5.27.json`, `CONVERGENCE-5.27.md` and `WINDOWS-CI-5.26.md` are in the folder.

It packs every report into **`EightMax-5.27-results.zip`** and prints the exit status (0 = every required check passed).

## Step 2: `Run 5.27 cash checks on this PC.bat`

The 5.27 verdicts that need hours of solving. Leave the PC idle for the first five minutes (a timing calibration).

* **Item 14:** the rbes trainer on the raked heads-up flop game, seeds 5201 to 5205, to 440 million deals, five
  seeds at a time on one thread each (about 8 to 10 hours).
* **Item 12:** the button-versus-big-blind pot at 100 bb with rake, 164 flops, 6 solves at a time, then the fitted
  estimate against the 64 held-out flops (about 5 to 7 hours, beside item 14).
* **Item 11:** after item 12, the limped pot on 16 flops, **one solve at a time**. A solve needs about 7 GB, and two at
  a time were killed by the development machine's memory limit (amendment 4). This takes about 11 to 20 hours, and
  the development machine could not finish it, so **the limped pot's verdict comes from this run**.
* **In all:** about 16 to 27 hours. This is estimated from the development machine (4 cores, with other jobs running),
  not measured on your PC. It uses up to 11 threads and about 10 GB of memory (about 8 GB during item 11).
* **Resumable:** close the window at any time and run the launcher again; a flop or rung that was cut off starts again.
* **Node.js:** Node.js 18 or later; if none is installed, the official Node.js 22.23.5 is downloaded once from
  nodejs.org (about 33 MB) into `source\tools\kit527\node` and used only if its SHA-256 is
  `4a191082e9706866830379d577d2cc8a50c776fcd9436a8d061b063ed0d9a0e3`.

It writes **`EightMax-5.27-pc-results.zip`** (the training states are left out). That is the file to send back.

## Still available from 5.26 and 5.25 (optional)

`Run 5.26 preflop fit on this PC.bat` (5.26 item 10, three-way values against a solve, about 2 to 4 hours) and
`Run 5.25 rbes uniform check.bat` still run on the 5.27 build. Run them after step 2 if you want those pending
verdicts.

## What to send back

* `EightMax-5.27-results.zip` and the exit status of step 1.
* `EightMax-5.27-pc-results.zip` from step 2.
