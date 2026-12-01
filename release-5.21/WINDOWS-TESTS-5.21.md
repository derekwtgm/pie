# EightMax 5.21: what to run on your PC

One launcher covers everything that 5.11 to 5.21 changed. Nothing from 5.11 onwards has run on your PC yet, so this
is the run that matters.

## Step 1 (the only required step): `Run 5.11 to 5.21 validation.bat`

Double-click it in the EightMax folder. Leave the PC on; it takes about 70 to 160 minutes. Nothing is installed and
your saved studies are not touched (everything is written to a temporary folder that is removed at the end).

It runs, in order:

1. the fourteen self-tests of `mwcli.exe` (5.7 to 5.20), one by one; each keeps its own report even if a later step
   fails;
2. the validation script `source\tools\validate_windows521.ps1` with **every** section: the 5.10 trainer against
   the recorded states, everything 5.11 to 5.20 added (philox64 streams, 6-max, satellites, pruning and frozen
   batches, bounties and future hands, the Ranked grouping, method exact-hu on the CPU **and on your GPU through
   its OpenCL driver**, bet sizes outside the tree, the 5.19 charts, the 5.20 cash rules), the CUDA section on your
   RTX 4060 Ti, and the new section "fixes 5.21":
   * fix 1: `EightMax.exe` gives the shipped bounty, future-hands and satellite studies the study identifier the
     Linux build gives them, and the page holds the code that imports the host's state;
   * fix 3: the page warns when Compact is chosen, and the Fast preset uses Detailed;
   * fix 4: the four heads-up presets solved by `EightMax.exe` on your processor (the AVX2 build) with one thread and
     with all 24 logical processors, to 1,000 iterations; at seven checkpoints the new full-precision check
     (`/api/check64`) must satisfy the three agreement rules of `validation\5.21\plan.json`;
3. at the end it puts every report into **`EightMax-5.21-results.zip`** in the EightMax folder and prints the overall
   exit status (0 = every required check passed).

## What to send back

1. **`EightMax-5.21-results.zip`** (it holds `Windows-validation-5.21.json` and `.txt`, the fourteen
   `Windows-selftest*-5.21.json`, and `hardware-validation.json` when the GPU section wrote it);
2. the **overall exit status** the window printed at the end (a number), and a photo or copy of the last screen if
   anything said FAILED.

If the archive could not be written, send every file named `Windows-*-5.21.json` and `Windows-*-5.21.txt`, and
`hardware-validation.json` if it is there.

## Optional, by hand (five minutes)

* Multiway tab: choose "Compact" under Hand grouping. A yellow note should appear saying Compact is not
  recommended; choose "Detailed" and it should disappear. Choose the Precision preset "Fast": Hand grouping should
  switch to Detailed.
* Study tab: open the built-in fixture with bounties ("pko6-bb-call-small"), "Open in Multiway tab", and train it
  with the desktop host for a few thousand updates. Through 5.20 this stopped with "Native state belongs to a
  different study"; in 5.21 it should train and show the strategy.

## What is not tested anywhere but on your PC

Your NVIDIA GPU (CUDA and OpenCL), more than 4 logical processors, Windows 11 itself, and the interface by hand on
Windows. The hosted Windows runner that ran this launcher before delivery (WINDOWS-CI-5.21.md) has no GPU.
