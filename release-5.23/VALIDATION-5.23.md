# EightMax 5.23: validation

Build `c456acab1e2a9979`. Development machine: Ubuntu 24.04 container, 4 logical processors, 15 GiB. Windows
programs: under Wine 9.0 on the same machine (packaging, section 6), and on a GitHub-hosted Windows runner after
packaging (`WINDOWS-CI-5.23.md`, delivered beside the archive). **Not on your PC.**

## 1. Baseline: 5.22

The delivered 5.22 archive (`release-5.22/EightMax-Windows-5.22.zip`) was extracted into an empty folder and rebuilt
with the toolchain of BUILD-5.22.md before any change: **the nine fingerprints of BUILD-5.22.md were identical**, and
`verify_build.js` found build `f238e05a4e03243f` everywhere. Your PC passed 5.22 (502 passed, 0 failed).

## 2. Nothing that existed before behaves differently (B0), against 5.22

`validation/5.23/b0_523.sh`, every comparison against the rebuilt 5.22 programs and sources (`validation/5.23/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs, every output of 5.23 against 5.22 | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file 5.23 did not change is the 5.22 file | **1,037 files identical, 0 unexpected differences** (the 28 changed or new files are those of BUILD-5.23.md) |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.22 web against 5.23 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.22 and 5.23 | **24 of 24 compared identical** (one configuration stops by design; the four 5.13 protocols identical) |

Every check exited 0.

## 3. The new tool: `mwcli --memory523`

| Test | Result |
|---|---|
| G1: for each of the four studies of measurement B at 48 MiB, one thread, the state `--memory523` saves equals the final checkpoint of `--monitor` (5.23, and the 5.22 `mwcli`) | **4 of 4 identical** (`validation/5.23/windows/data523.json`) |
| G1 with 4 threads (PowerShell section "5.23" on Linux, section 5) | **4 of 4 identical** |
| `tests/v523.test.js` (6 tests): G1 and the recorded states; the report (peaks after creation, training and export; the table; the stop reason; stdout equals the file); `export=0`; the update bound and the time limit; refusals write nothing; the specs are those the page makes; the plan and the scripts; the launchers are the generated files | **6 of 6** |
| The states on Windows: `mwcli.exe --memory523` under Wine (packaging step 3) | section 6 |

## 4. The 5.23 tree

* **The second build:** 9 of 9 artifacts identical, from a second copy of the source in another directory
  (`validation/5.23/reproducible-build-5.23.txt`).
* **Every self-test** of the 5.23 `mwcli`: **all seventeen exit 0** (4.7, 4.8, 4.9, 5.7, 5.7.1, 5.8 to 5.18, 5.20),
  every check passed (`validation/5.23/selftests-5.23.txt`).
* **The regression suite** (in two parts: the first part was stopped by the session's two-hour limit during `v56`; the
  second part ran `v56` to `wide` again; `validation/5.23/regression-5.23-part*.tap.gz`): **861 test results, 858
  passed, 1 failed, 2 skipped.** Skipped: the 4.9 read-only folder test (running as root), the 5.17 OpenCL path (no
  OpenCL device).
* **The one failure is intermittent and is not caused by 5.23.** It is the 5.20 heads-up check C1(d), "native
  exploitability after 100 iterations against the JS core". It compares a figure the desktop host prints to 4
  decimals, and its margin is about 2e-4. Run alone (`validation/5.23/hu-c1d-reruns.txt`): with the **5.22** host
  rebuilt from the delivered archive it failed 3 of 4 runs; with the 5.23 host it passed 4 of 5. The host is built
  from the 5.22 source (B0 (b)). It also failed once in the 5.21 baseline run of 5.22 and passed alone (VALIDATION-5.22.md, section 1). I have not changed the test.
* **A first candidate was not released** (build `919eb135b177ca1d`): 9 workflow checks of `v59` to `v519` still named
  the 5.22 script (BUILD-5.23.md). They were corrected; everything in this file was run on `c456acab1e2a9979`.

## 5. The Windows script with PowerShell on Linux

`validate_windows523.ps1` with PowerShell 7.4.6 on Linux against the Linux programs, sections "environment" and
"5.23" kept (`validation/5.23/powershell/`): **4 of 4 passed** (the other sections were removed for this run, so the script lists them as untested and exits 1;
that is the design of the partial run). The section "5.23": `--memory523` saves the four Linux states; G1 with
4 threads, 4 of 4; the measurement check (both measurements in their quick form) exit 0 in 248 s; information: at
224 MiB with 4 threads, turn8-all peaks at 274 MiB with the default trainer and 287 MiB with rbes.

## 6. Packaging under Wine

`validation/5.23/release523.py --wine` builds the archive and then checks the Windows programs extracted from it
under Wine 9.0 (step 3). Steps 1 to 4 of 5.22 are unchanged. The 5.23 checks: `mwcli.exe --memory523` saves the four
Linux states of measurement B, and `mwcli.exe --monitor` writes the same states (G1). The result of every check is
recorded in `EightMax-Windows-5.23.identity.json`, delivered beside the archive; the archive cannot contain its own
checksum. Wine is not Windows; the hosted runner and your PC are the Windows evidence.

## 7. What is untested

Your PC: Windows 11, the i7-13700F with 24 logical processors, 16 GB, the RTX 4060 Ti. The 1,024 s comparison and the
memory measurement at 1,024, 1,536 and 2,048 MiB are decided there and nowhere else. Whether Defender flags the new
`mwcli.exe`.
