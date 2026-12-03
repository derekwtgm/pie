# EightMax 5.23: what to run on your PC

5.11 to 5.22 passed on your PC (502 passed, 0 failed, GPU sections included), and the 5.22 long comparison held. 5.23
has run on Linux, under Wine and on a hosted Windows runner, not on your PC.

5.23 is a new build. The engine, the interface and every format keep their 5.22 source, so your studies, states and
checkpoints keep their bytes and their trainer. What changes: `mwcli.exe` gains `--memory523`, which measures the
engine's memory the way the app uses it. The two measurements that 5.22 left open now ship with the release.

**A new `mwcli.exe` may be flagged by Defender again**, as 5.22's was. If that happens, put
`Allow 5.23 mwcli in Defender.bat` and `allow-mwcli-5.23.ps1` (both delivered beside the archive) in the EightMax
folder and double-click the .bat. It asks for administrator permission once, adds an exclusion for that one file,
restores it from quarantine, and checks it against the 5.23 hash (it removes the exclusion if the file is not 5.23's).

## Step 1 (required): `Run 5.11 to 5.23 validation.bat`

Double-click it in the EightMax folder. It takes about 75 to 175 minutes; nothing is installed. It runs:

1. the fourteen self-tests of `mwcli.exe`;
2. `source\tools\validate_windows523.ps1`: every section of 5.22, plus the new section **"5.23"**:
   * `mwcli.exe --memory523` saves the states recorded on Linux for the four studies of the memory measurement;
   * G1: with every logical processor, its state equals the final checkpoint of `mwcli.exe --monitor`;
   * the measurement check: both measurements in their quick form;
   * information: peak memory on this PC;
3. it packs every report into **`EightMax-5.23-results.zip`** and prints the exit status (0 = every required check passed).

## Step 2: `Run 5.23 rbes 1024 s comparison.bat` (about 4 hours; resumable)

rbes against the default trainer at 1,024 s of training on rg-turn4 and rg-river3, the two games where the lead of rbes
shrank in 5.22. First the 12-value self-check L1, then 40 units, six at a time. Leave the PC alone.

## Step 3: `Run 5.23 memory measurement.bat` (at most 2 hours)

The peak memory of both trainers at 1,024, 1,536 and 2,048 MiB, on the Turn and River examples with eight players.
It measures the engine on the app's path: train, then save the state once. The run is twelve trainings, one at a
time. Run it after step 2, not at the same time.

## The rules (written before any run: `source\tools\kit523\plan-5.23.json`)

* **1,024 s:** if rbes is **worse** on either game, or reaches the table limit where the default does not, the next
  release withdraws the automatic choice of rbes. Otherwise the choice stays.
* **Memory:** Automatic may choose rbes up to the largest budget at which (M1a) rbes peaks at most 300 MiB above the
  default and (M1b) every peak is at most 8,192 MiB, with every run at the table limit.

  | the rule holds up to | the cap in the next release |
  |---|---|
  | 2,048 MiB | the 1,536 MiB cap is removed |
  | 1,536 MiB | the cap stays |
  | 1,024 MiB | the cap is lowered to 1,024 MiB |
  | not even 1,024 MiB | the cap is lowered to 224 MiB |

## What to send back

1. `EightMax-5.23-results.zip` and the exit status step 1 printed.
2. From `rbes-1024-results`: `summary.txt`, `summary.json`, `raw.jsonl`, `plan.json`, `machine.txt`.
3. From `memory-5.23-results`: `summary.txt`, `summary.json`, `rows.jsonl`, `plan.json`, `machine.txt`.
