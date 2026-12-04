# EightMax 5.25: what to run on your PC

5.23 passed on your PC; 5.24 has not run there yet. 5.25 has run on Linux, under Wine and on a hosted Windows runner
(WINDOWS-CI-5.25.md), not on your PC. The one validation launcher covers 5.11 to 5.25, so it also covers 5.24.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Unchanged from 5.24. Double-click it in the EightMax folder; Windows asks once for administrator permission. For
`EightMax.exe`, `mwcli.exe`, `eqtime.exe` and `gpustress.exe` only, it adds one exclusion per file, restores a file
Defender has quarantined, and checks each against `SHA256SUMS.txt`. It ends with "4 of 4 programs match
SHA256SUMS.txt" and writes `allow-defender-5.24.log`. If a file does not match, it removes that exclusion again:
extract the archive again and do not run that file. To report the detection to Microsoft as a false positive, see
`DEFENDER-REPORT-5.25.md`.

## Step 1 (required): `Run 5.11 to 5.25 validation.bat`

About 75 to 175 minutes; nothing is installed. It runs the self-tests of `mwcli.exe`, then
`source\tools\validate_windows525.ps1`: every section of 5.24, plus the section **"5.25"**:

* the page shows BB in the First in row of the preflop chart, disabled, with the note "BB wins if everyone folds";
* `WINDOWS-CI-5.24.md` and `DEFENDER-REPORT-5.25.md` are in the folder;
* the two measurement launchers of 5.25 and their scripts are present.

It packs every report into **`EightMax-5.25-results.zip`** and prints the exit status (0 = every required check
passed).

## Step 2 (optional, information): `Run 5.25 grouped rbes comparison.bat`

About 2 hours; at most six runs at a time; no GPU. Item 3: rbes against the default trainer with Compact and Detailed
hand groups on the two flop games rbes accepts, 256 s per run, seeds 5251 to 5260. On the development machine
neither grouping became a candidate (FINAL-REPORT-5.25.md), so this run cannot change Automatic; it shows the trend
at a longer budget on your processor. It first runs the 5.22 self-check
of `eqtime.exe` (12 of 12 identical values). It can be interrupted and started again. Send back from
`grouped-rbes-results`: `summary.txt`, `summary.json`, `raw.jsonl`, `plan.json`, `machine.txt`.

## Step 3 (optional): `Run 5.25 rbes uniform check.bat`

About 1.5 hours; at most six runs at a time; no GPU. Item 2: the candidate rbes-5.25-uniform on the 20 seeds of
rg-river3, each trained to the deal count rbes reached there on your PC in 5.23. It first checks that your PC gives
the development machine's values on three seeds. Send back from `rbes-uniform-results`: `summary.txt`,
`summary.json`, `raw.jsonl`, `plan.json`, `machine.txt`.

Close other heavy programs during steps 2 and 3 (step 2 compares at equal time). If you run only one of them, run
step 3: it is the one verdict of 5.25 that waits for your PC.

## What to send back

`EightMax-5.25-results.zip` and the exit status of step 1; the five files of steps 2 and 3 for each one you ran. If you ran step 0, also `allow-defender-5.24.log`.
