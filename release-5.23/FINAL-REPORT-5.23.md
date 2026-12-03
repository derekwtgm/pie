# EightMax 5.23: final report

5.23 is a new build (`c456acab1e2a9979`). It replaces the 5.23 measurement kit, which was never run on your PC. It adds
one tool, `mwcli --memory523`, and ships the two measurements that 5.22 left open. The engine, the interface, eqtime,
the desktop host and every format keep their 5.22 source byte for byte. Your studies, fixtures, states and checkpoints
keep their bytes and their trainer.

## The correction

The kit's report said that the memory budget limits the table, not the program, with peaks of 4.4 to 9.5 GB. **That
finding is withdrawn.** The peaks were those of the measuring tool, `mwcli --monitor`: at every evaluation it exports
the state, parses it into an analysis copy and keeps the previous copy. The engine on the app's path (create, train,
export once, as the desktop host does for the page) stays near the budget plus one exported state. On the development
machine: about 0.85 to 1.2 GB at a 1,024 MiB budget, about 2.1 to 2.3 GB at 2,048 MiB (information). The instrument
of measurement B is now `mwcli.exe --memory523` (plan-5.23.json, "B amendment 3", written before any run of this build
and before any run on your PC). Studies, budgets, M1a, M1b and the cap rule are unchanged.

## Proven (holds by construction or by exact comparison)

* **Nothing that existed behaves differently.** Every source file outside the 28 listed changes is the 5.22 file (1,037
  files), and every comparison of B0 against the rebuilt 5.22 programs is identical: 225 configurations and 1,782
  training runs, 224 fixtures, 4 heads-up cores, 26 regenerated fixtures, 119 JavaScript spots, 24 continued trainings.
* **`--memory523` trains the engine unchanged (G1).** Its saved state equals the final checkpoint of `--monitor` byte
  for byte: 4 of 4 studies with one thread (also against the 5.22 `mwcli`) and with 4 threads.
* **The build is reproducible:** two builds from two copies of the source, 9 of 9 artifacts identical.

## Tested here (development machine, Wine, hosted Windows runner)

* All seventeen `mwcli` self-tests pass. The regression suite: 861 results, 858 passed, 2 skipped, and **1 failed**:
  the 5.20 heads-up check C1(d). It fails intermittently with the 5.22 host as well (3 of 4 runs alone), so it is not
  caused by 5.23. I have not loosened it (VALIDATION-5.23.md, section 4).
* The Windows section "5.23" with PowerShell on Linux, and the Windows programs under Wine while packaging.
* The hosted Windows runner ran the delivered archive: `WINDOWS-CI-5.23.md`, beside the archive.

## Untested on your hardware

* Everything on your PC: Windows 11, i7-13700F, 16 GB, RTX 4060 Ti.
* **The two decisions.** rbes against the default trainer at 1,024 s (rule W1024), and the memory cap (M1a, M1b at
  1,024, 1,536 and 2,048 MiB). They are decided on your PC only. Nothing here or on a hosted runner decides them.
* Whether Defender flags the new `mwcli.exe`. 5.22's was flagged (`Trojan:Win32/Wacatac.C!ml`). If it happens, use
  `Allow 5.23 mwcli in Defender.bat` with `allow-mwcli-5.23.ps1`, delivered beside the archive. It is bound to the 5.23
  hash `013b2125…5c91`.

## What to run

See WINDOWS-TESTS-5.23.md:
1. `Run 5.11 to 5.23 validation.bat`.
2. `Run 5.23 rbes 1024 s comparison.bat`, about 4 hours.
3. `Run 5.23 memory measurement.bat`, at most 2 hours.

Then send back the files that file lists.

No percentage of GTO is stated anywhere in this release.
