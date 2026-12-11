# EightMax 5.35: what to run on your PC

Filed so far:

* your 5.34 validation results (`release-5.34/pc-results/EightMax-5.34-results.zip`, byte for byte): 558 passed, 0
  failed, 0 skipped, 0 untested, build `93c7fae24fb09741` (`CHECK-5.34-results.md`);
* your chart check of 5.34 (`release-5.34/pc-results/EightMax-5.34-chart-check-results.zip`, byte for byte): 1,440 of
  1,440 solves (`CHECK-5.34-chart-check-results.md`), from which G534 and the retest were decided.

5.35 itself has not run on your PC. Whether the 5.35 hosted Windows run passed is recorded in WINDOWS-CI-5.35.md,
written after delivery.

5.35 has **no long launcher**: the round-2 chart R2 was solved on the development machine (about 24 seconds). Extract
5.35 into a **new, empty folder**; the 5.34 folder stays as it is.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. It ends with "4 of 4 programs match SHA256SUMS.txt".

## Step 1 (required): `Run 5.11 to 5.35 validation.bat`

This one launcher covers 5.11 to 5.35. It takes about 75 to 200 minutes, installs nothing, and runs inside the thread
limit.

**It may not run while a long launcher runs.** It runs the busy check of 5.34 first. It refuses, in any folder, while
Stage A or the three-way test of 5.32, round 2 of 5.33, or the chart check of 5.34 runs, with a line such as:

> REFUSED: The validation of 5.11 to 5.35 does not run while the chart check of 5.34 runs (process …)

Then it runs nothing and exits with status 3. Start it again once that run has finished.

**What it runs:** the self-tests of `mwcli.exe`, then `source\tools\validate_windows535.ps1`. That script holds every
section of 5.34, plus a new section **"5.35"** with six checks:

* **The library** `source\web\lib_deeplib535.js` is the one this release measured (its SHA-256): the chart model
  pf-5.31-fs-v1-r2, six-max 25 bb only, 8 pots (7 with values from flop solves), round 2, shown first or not exactly as
  `validation\5.35\chart\decision.json` says.
* **The chart.** `chart-R2.json` is the one recorded (its SHA-256), with the iterations and the packed exploitability
  the library states. The two solves of R2 were the same. `chart-R2.state` is delivered beside the archive (the 100 MiB
  limit); if you put it in the folder, its SHA-256 is checked too.
* **The page** carries both libraries of pf-5.31-fs-v1 (round 1 and round 2) and the third chart choice, and the
  browser check of the release passed (`validation\5.35\ui535.json`).
* **Unchanged, byte for byte:** every other chart library (round 1 included), the chart-check kit of 5.34 and the
  round-2 kit of 5.33 with their tools and launchers, the 5.34 validation script and its launcher, and the Defender
  allow tool (40 files, `validation\5.35\keep-5.34.json`).
* **The launcher** runs the busy check of 5.34 before anything else.
* **Files:** `plan-5.35.json`, `CONVERGENCE-5.35.md` and `WINDOWS-CI-5.34.md` are in the folder, with the records of
  R2 in `validation\5.35\chart`.

The sections of 5.30 to 5.33 that list the chart libraries accept the round-2 library, at its SHA-256.

**Send back:** **`EightMax-5.35-results.zip`** and the exit status (0 means every required check passed).

## Optional: look at the page

Open `EightMax-Offline.html`, choose 6-max, 15–100bb, 25bb. The chart choice shows three charts: "5.18", "5.33 flop
solves, round 1 (experimental)" and "5.35 flop solves, round 2 (experimental)". "5.18" is shown first: rule F4 failed
(CONVERGENCE-5.35.md). Each note says what the chart is and why it is or is not shown first.

## The launchers shipped unchanged

`Run 5.34 chart check on this PC.bat`, `Run 5.33 round 2 on this PC.bat` and the 5.32 launchers are shipped byte for
byte. There is nothing new for them to do: their results are filed. The older validation launchers (up to
`Run 5.11 to 5.34 validation.bat`) do not know 5.35; use `Run 5.11 to 5.35 validation.bat`.

## What to send back

`EightMax-5.35-results.zip` and the exit status of step 1.
