# EightMax 5.24: final report

5.24 is a new build (`78d3759b04b55a3b`). It applies the two decisions your PC made in 5.23 and ships a Defender allow
tool. The engine, eqtime, the desktop host and every format keep their 5.23 source byte for byte. Your studies,
fixtures, states and checkpoints keep their bytes and their trainer.

## The decisions, by the rules written before the runs (plan-5.23.json)

| measurement on your PC | result | 5.24 |
|---|---|---|
| A: rbes against the default at 1,024 s (W1024) | not triggered: rg-turn4 0.942, rg-river3 0.770, both unresolved | the automatic choice of rbes **stays** |
| B: peak memory at 1,024, 1,536, 2,048 MiB (M1a, M1b) | hold at every budget (largest excess +45 MiB, largest peak 2,248 MiB) | the **1,536 MiB cap is removed**: Automatic may choose rbes up to 2,048 MiB |

"Unresolved" means rbes is not shown to be better at 1,024 s on those two games; it was not worse.

## Proven (holds by construction or by exact comparison)

* **Nothing that existed behaves differently** outside the one intended change. Every source file outside the listed
  changes is the 5.23 file (1,048 files), and every comparison of B0 against the rebuilt 5.23 programs is identical:
  225 configurations and 1,782 training runs, 224 fixtures, 4 heads-up cores, 26 regenerated fixtures, 119
  JavaScript spots, 24 continued trainings.
* **The change is exactly the cap.** Of 280 trainer-choice configurations compared with 5.23, 276 are the same and 4
  change: Automatic above 1,536 MiB where only the cap kept the default.
* **The engine receives nothing new:** the rbes spec at 2,048 MiB is the 5.23 rbes spec byte for byte, and its state
  after 40 updates is the same with 1 and 4 threads. A study saved by 5.23 keeps its trainer.
* **The build is reproducible:** two builds from two copies of the source, 9 of 9 artifacts identical.

## Tested here (development machine, Wine, hosted Windows runner)

* All seventeen `mwcli` self-tests pass. The regression suite: 869 results, 866 passed, 2 skipped, and **1 failed**:
  the 5.20 heads-up check C1(d), which fails intermittently with the 5.23 host as well (1 of 5 runs alone; 3 of 5 with
  the 5.24 host, built from the same source). I have not loosened it (VALIDATION-5.24.md, section 4).
* The Windows section "5.24" with PowerShell on Linux (4 of 4), and the Windows programs under Wine while packaging.
* The Defender tool with `-CheckOnly` everywhere, and in full mode only with Defender stubbed (tests) and on the
  hosted runner (information).
* One candidate build was not released: its Defender tool failed where `ProgramFiles` is unset (BUILD-5.24.md).
* The hosted Windows runner ran the delivered archive: `WINDOWS-CI-5.24.md`, beside the archive.

## Untested on your hardware

* Everything on your PC: Windows 11, i7-13700F, 16 GB, RTX 4060 Ti.
* Whether Defender flags a program of this build, and the Defender tool in full mode against your Defender.
* rbes's convergence in full-length studies above 1,536 MiB. Measurement B decided memory only.

## What to run

See WINDOWS-TESTS-5.24.md: `Allow EightMax programs in Defender.bat` if Defender removes or blocks a program, then
`Run 5.11 to 5.24 validation.bat`. Send back `EightMax-5.24-results.zip` and the exit status.

No percentage of GTO is stated anywhere in this release.
