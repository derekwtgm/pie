# EightMax 5.24: what to run on your PC

5.23 passed on your PC (run 2: every check passed after Defender was told to allow the programs), and both 5.23
measurements were decided there. 5.24 applies those decisions. It has run on Linux, under Wine and on a hosted Windows
runner, not on your PC.

## Step 0 (if Defender removes or blocks a program): `Allow EightMax programs in Defender.bat`

Double-click it in the EightMax folder. Windows asks once for administrator permission. For `EightMax.exe`,
`mwcli.exe`, `eqtime.exe` and `gpustress.exe` only, it adds one exclusion per file, restores a file Defender has
quarantined, and checks each against `SHA256SUMS.txt`. It ends with "4 of 4 programs match SHA256SUMS.txt" and writes
`allow-defender-5.24.log`. If a file does not match, it removes that exclusion again: extract the archive again and
do not run that file. You may run it before step 1 to avoid the problem of 5.23's first run.

## Step 1 (required): `Run 5.11 to 5.24 validation.bat`

Double-click it in the EightMax folder. It takes about 75 to 175 minutes; nothing is installed. It runs:

1. the self-tests of `mwcli.exe`;
2. `source\tools\validate_windows524.ps1`: every section of 5.23, plus the new section **"5.24"**:
   * the page holds the 5.24 rule (Automatic may choose rbes up to 2,048 MiB);
   * the Automatic study at 2,048 MiB (rbes) trains 40 updates to the state recorded on Linux, with one thread and
     with every logical processor;
   * `allow_defender524.ps1 -CheckOnly`: the four programs match `SHA256SUMS.txt` (nothing is changed in Defender);
3. it packs every report into **`EightMax-5.24-results.zip`** and prints the exit status (0 = every required check
   passed).

No new measurement. The 5.23 measurement launchers are still in the folder, for reference; you do not need to run
them again.

## What to send back

`EightMax-5.24-results.zip` and the exit status step 1 printed. If you ran step 0, also `allow-defender-5.24.log`.
