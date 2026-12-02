# EightMax 5.22: what to run on your PC

5.11 to 5.21 passed on your PC (495 passed, 0 failed, GPU sections included). 5.22 has run on Linux, under Wine and on
a hosted Windows runner, not on your PC.

## Step 1 (required): `Run 5.11 to 5.22 validation.bat`

Double-click it in the EightMax folder. About 75 to 170 minutes; nothing is installed and your saved studies are not
touched. It runs:

1. the fourteen self-tests of `mwcli.exe` (5.7 to 5.20), one by one;
2. the validation script `source\tools\validate_windows522.ps1` with every section of 5.21 (so everything 5.11 to 5.21
   checked, the GPU sections included) and the new section **"5.22"**:
   * item 3: the page holds the one table of position names; `mwcli.exe` names the six seats of a six-seat preflop
     study UTG, HJ, CO, BTN, SB, BB in its exported report;
   * item 1: the page holds the trainer rule and the Trainer setting; the reference study (11 hands a seat, Exact
     cards, turn start) trained with rbes and with the default trainer writes the states recorded on Linux; a frozen
     rbes batch writes one state with one thread and with all 24 logical processors; `EightMax.exe` gives the rbes
     study the identifier the page computes and keeps the default study's identifier of 5.21; information: memory
     and the table limit of both trainers on a 224 MiB study with every logical processor;
   * item 2: the self-check L1 of the long comparison (`eqtime.exe rbes-long --quick`, two to five minutes: 12
     values must equal the 5.13 Linux build bit for bit);
3. it packs every report into **`EightMax-5.22-results.zip`** and prints the overall exit status (0 = every required
   check passed).

## Step 2 (the long comparison, item 2): `Run 5.22 rbes long comparison.bat`

When the PC can be left alone for about **3.6 hours** (six runs at a time on the i7-13700F). It is resumable: if it is
interrupted, start it again and it continues with the units that are missing. The rule, including what would
withdraw the automatic choice of rbes, was written before any run (CONVERGENCE-5.22.md, section 2).

* Short on time: `Run 5.22 rbes long comparison 64 s only.bat` (about 45 minutes) runs the 64 s family alone into the
  same folder; the full launcher started later adds the 256 s family.
* Optional two-to-five-minute check first: `Run 5.22 rbes long quick trial.bat` (it must print
  `L1 self-check ... 12 of 12 identical: PASSED`; it is never a result).

## Step 3 (optional, five minutes by hand)

* Preflop tab, 6-max: the seats read UTG, HJ, CO, BTN, SB, BB; on the 15–100bb chart "UTG to act", and after "Fold",
  "HJ to act".
* Multiway tab: the new **Trainer** setting (Automatic) and the line under it that says which trainer a solve would
  use and why. With the desktop host, choose a River example, Exact cards, External sampling and ranges of 10 or more
  hands: the line names rbes; switch to Detailed: it names the default trainer and the reason.

## What to send back

1. `EightMax-5.22-results.zip` (written by step 1) and the overall exit status it printed.
2. After step 2: from the folder `rbes-long-results`, the five files `summary.txt`, `summary.json`, `raw.jsonl`,
   `plan.json`, `machine.txt` (not the `units` subfolder). If you ran only the 64 s family, send the same five files.
