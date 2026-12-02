# EightMax 5.23: what to run on your PC

5.23 is a measurement kit, not a new build. It runs the **unchanged 5.22 programs** (build `f238e05a4e03243f`), the
ones your PC validated (502 passed, 0 failed) and whose `mwcli.exe` your antivirus now allows. Every script checks the
SHA-256 of `eqtime.exe` and `mwcli.exe` and refuses any other build.

## Install

Extract `EightMax-5.23-kit.zip` into the folder that holds your 5.22 `EightMax` folder (the archive's top folder is
`EightMax`, so its files land beside `EightMax.exe`): three launchers and a `kit523` folder. Nothing else changes.

## Step 1: `Run 5.23 kit check.bat` (about 5 minutes)

Both parts in short form; it must end with `Kit check: ... PASSED`. Never a result.

## Step 2: `Run 5.23 rbes 1024 s comparison.bat` (about 4 hours; resumable)

rbes against the default trainer at 1,024 s of training on rg-turn4 and rg-river3, the two games where the lead of rbes
shrank from 1 s to 256 s. First the 12-value self-check of 5.22 (L1), then 40 units, six at a time. Leave the PC alone.

Send back from `rbes-1024-results`: **`summary.txt`, `summary.json`, `raw.jsonl`, `plan.json`, `machine.txt`**.

## Step 3: `Run 5.23 memory measurement.bat` (at most 3 hours)

The peak memory of both trainers at 1,024, 1,536 and 2,048 MiB on the form's Turn example with three, four and five
players, all hands, every logical processor, one run at a time. **Close other programs**: a 2,048 MiB run can use
10 GB or more. Run it after step 2, not at the same time.

Send back from `memory-5.23-results`: **`summary.txt`, `summary.json`, `rows.jsonl`, `plan.json`, `machine.txt`**.

## The rules (written before any run: `plan-5.23.json`)

* **1,024 s:** if rbes is **worse** on either game (the whole Bonferroni interval of the mean log-ratio above 0), or
  reaches the table limit where the default does not, the next release withdraws the automatic choice of rbes
  (Automatic goes back to the default trainer; rbes stays an explicit setting; studies trained with rbes keep their
  trainer and states). Otherwise the choice stays. L1 must pass; each game needs 18 of 20 valid seeds.
* **Memory:** Automatic may choose rbes up to the largest budget at which (M1a) rbes peaks at most 300 MiB above the
  default and (M1b) every peak is at most 8,192 MiB with every run complete. 2,048 MiB: the cap of 1,536 MiB is removed
  in the next release; 1,536 MiB: it stays; 1,024 MiB: lowered to 1,024 MiB; neither: lowered to 224 MiB.
  Amendment 1 (committed before any run on your PC): the studies are the Turn example with 3, 4 and 5 players (the
  2-player study fits in 62 MiB of table and measures nothing at these budgets), and a run whose table has stopped
  growing counts as complete.
