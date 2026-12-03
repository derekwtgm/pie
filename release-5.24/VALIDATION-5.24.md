# EightMax 5.24: validation

Build `78d3759b04b55a3b`. Development machine: Ubuntu 24.04 container, 4 logical processors, 15 GiB. Windows
programs: under Wine 9.0 on the same machine (packaging, section 6), and on a GitHub-hosted Windows runner after
packaging (`WINDOWS-CI-5.24.md`, delivered beside the archive). **Not on your PC.**

## 1. Baseline: 5.23

The delivered 5.23 archive (`release-5.23/EightMax-Windows-5.23.zip`) was extracted into an empty folder and rebuilt
with the toolchain of BUILD-5.23.md before any change: **the fingerprints of BUILD-5.23.md were identical**, and
`verify_build.js` found build `c456acab1e2a9979` everywhere. Your PC passed 5.23 (run 2) and decided both of its
measurements (release-5.23/RESULTS-YOUR-PC-5.23.md).

## 2. Nothing that existed before behaves differently (B0), against 5.23

`validation/5.24/b0_524.sh`, every comparison against the rebuilt 5.23 programs and sources (`validation/5.24/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs, every output of 5.24 against 5.23 | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file 5.24 did not change is the 5.23 file | **1,048 files identical, 0 unexpected differences** (the changed or new files are those of BUILD-5.24.md) |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.23 web against 5.24 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.23 and 5.24 | **24 of 24 compared identical** (one configuration stops by design; the four 5.13 protocols identical) |

Every check exited 0. These configurations do not use Automatic above 1,536 MiB, the one place where 5.24 chooses
differently; section 3 covers that place.

## 3. The change: Automatic up to 2,048 MiB

| Test (`tests/v524.test.js`) | Result |
|---|---|
| T1: with every condition met, Automatic chooses rbes at 112, 1,024, 1,536, 1,537 and 2,048 MiB; each failing condition keeps the default; above 2,048 MiB the default, with the reason naming measurement B | pass |
| T2: against the 5.23 source, 14 configurations × 5 budgets × 4 trainer settings (280): **276 give the same choice, spec and saved configuration** (apart from the wording of the budget reason); **exactly 4 change**, Automatic with every condition met and with 9 hands at 1,537 and 2,048 MiB, where only the cap kept the default in 5.23 | pass |
| T3: a study saved by 5.23 (Automatic, 2,048 MiB, default trainer) keeps the default trainer, its spec and so its states; one saved with rbes keeps rbes | pass |
| T4: the rbes spec at 2,048 MiB is the 5.23 rbes spec byte for byte, with the same host identifier; the page makes `kit523/specs/turn8-all-rbes.json` for the Automatic eight-player Turn study, and `data524.json` holds the Linux state | pass |
| T5: the Defender tool: 4 of 4 with `-CheckOnly` (also without `ProgramFiles`); with Defender stubbed, one exclusion per program; a mismatched file loses its exclusion (exit 3); a missing file is restored or reported (exit 2); no `SHA256SUMS.txt`, exit 4; ASCII and no checksum in the script | pass |
| T5/T6: the launchers and the validation script are those `make_script524.py` writes; the Defender launcher asks for administrator rights | pass |
| the plan ships with the release; the version is 5.24 | pass |

`tests/v522.test.js`: its case "Automatic above 1,536 MiB keeps the default" now reads "Automatic at 2,048 MiB chooses
rbes"; every other case of 5.22 unchanged and passing.

## 4. The 5.24 tree

* **The second build:** 9 of 9 artifacts identical, from a second copy of the source in another directory
  (`validation/5.24/reproducible-build-5.24.txt`).
* **Every self-test** of the 5.24 `mwcli`: **all seventeen exit 0** (4.7, 4.8, 4.9, 5.7, 5.7.1, 5.8 to 5.18, 5.20),
  every check passed (`validation/5.24/selftests-5.24.txt`).
* **The regression suite** (one run, `validation/5.24/regression-5.24.tap.gz`): **869 test results, 866 passed,
  1 failed, 2 skipped.** Skipped: the 4.9 read-only folder test (running as root), the 5.17 OpenCL path (no OpenCL
  device).
* **The one failure is the intermittent 5.20 heads-up check C1(d)** ("native exploitability after 100 iterations
  against the JS core"), as in 5.22 and 5.23. Run alone (`validation/5.24/hu-c1d-reruns.txt`): with the 5.24 host it
  failed 3 of 5 runs, with the **5.23** host rebuilt from the delivered archive 1 of 5. The host is built from the 5.23
  source (B0 (b)). I have not changed the test.
* **A first candidate was not released** (build `2d032b5108d89ea4`): `allow_defender524.ps1` failed where
  `ProgramFiles` is unset (BUILD-5.24.md). Everything in this file was run on `78d3759b04b55a3b`.

## 5. The Windows script with PowerShell on Linux

`validate_windows524.ps1` with PowerShell 7.4.6 on Linux against the Linux programs, sections "environment" and
"5.24" kept (`validation/5.24/powershell/`): **4 of 4 passed** (the other sections were removed for this run, so the
script lists them as untested and exits 1; that is the design of the partial run). The section "5.24": the page holds
the rule; the Automatic study at 2,048 MiB reaches the Linux state with 1 and 4 threads; `allow_defender524.ps1
-CheckOnly` finds 4 of 4 programs equal to a `SHA256SUMS.txt` written for them.

## 6. Packaging under Wine

`validation/5.24/release524.py --wine` builds the archive and then checks the Windows programs extracted from it under
Wine 9.0 (step 3). Steps 1 to 4 of 5.23 are unchanged. The 5.24 checks: the shipped `mwcli.exe` trains the Automatic
study at 2,048 MiB to the Linux state with 1 and 4 threads; the shipped page holds `EM.RBES_AUTO_MAX_BUDGET_MIB=2048;`;
`allow_defender524.ps1 -CheckOnly` (PowerShell 7 on Linux) finds the four programs of the extracted copy equal to its
`SHA256SUMS.txt`. The result of every check is recorded in `EightMax-Windows-5.24.identity.json`, delivered beside the
archive; the archive cannot contain its own checksum. Wine is not Windows; the hosted runner and your PC are the
Windows evidence.

## 7. What is untested

Your PC: Windows 11, the i7-13700F with 24 logical processors, 16 GB, the RTX 4060 Ti. Whether Defender flags a
program of this build, and what `Allow EightMax programs in Defender.bat` does with your Defender (on the hosted runner
it ran as information, WINDOWS-CI-5.24.md). rbes above 1,536 MiB in a full-length study on your PC: measurement B
covered memory, not convergence at those budgets; the 5.13 equal-time result that grounds the automatic choice was
measured at smaller budgets.
