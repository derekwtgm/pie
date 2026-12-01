# EightMax 5.21: validation

Build `a03b4ec393af1d3a`. Development machine: Ubuntu 24.04 container, 4 logical processors, 15 GiB (AVX2 and FMA).
Windows programs: under Wine 9.0 on the same machine, and on a GitHub-hosted Windows runner (section 5). Not on your
PC.

## 1. Baseline: 5.20

The delivered 5.20 archive (SHA-256 `5d65f72b…1794`, as its identity file says) was extracted into an empty folder and
its source rebuilt before any change: **10 of 10 artifacts byte-identical** to the delivered ones (the four Windows
programs, the four Linux programs of `release-5.20/linux-bin`, the interface; the WebAssembly cores too).
`verify_build.js` found build `85e8d7f80087729b` in every executable and the interface. On that tree:

* **every self-test** of `mwcli` (4.7, 4.8, 4.9, 5.7, 5.7.1, 5.8, 5.9, 5.10 to 5.18, 5.20; seventeen): **all exit 0**
  (`validation/5.21/baseline/selftests-5.20.txt`; `--selftest520` 105 of 105, as recorded for 5.20);
* **the regression suite:** 831 tests, **823 passed**, 6 failed, 2 skipped. **Each of the six passed when run again alone**
  (`validation/5.21/baseline/rerun-alone-5.20.txt`): three are timing or memory checks that the load of this machine
  upset (5.1 crossover, 5.10 rbes beside the simulated CUDA route, 5.7.1 process memory budget: the fix-2 ladder and
  the fix-4 measurement ran beside the suite, load average 5 to 9 on 4 processors); three compare with the older
  programs in `validation/5.13`, `5.14` and `5.15/linux-bin`, which the ZIP stores without the executable bit
  (`release520.py` sets it when it extracts; my extraction had not): with the bit set they pass. Skipped: the 4.9
  read-only folder test (running as root) and the 5.17 OpenCL path (no OpenCL device). The 0.15-second test of 5.3
  passed in this run (the machine was busy, which is exactly when it passes).

## 2. Nothing that existed before behaves differently (B0), against 5.20

`validation/5.21/b0_521.sh`, every comparison against the unchanged 5.20 programs and sources
(`validation/5.21/b0/`):

| Check | Result |
|---|---|
| (a) `tools/identity57.py`: 225 configurations (games, fixtures, trainer configurations, thread counts), 1,782 trainings | **225 of 225 identical**, exit 0 |
| (a') `validation/5.19/identity519.py`: every fixture, default and rbes, 5.10 and philox64 streams, one deal and frozen batches | **224 of 224 identical**, exit 0 |
| (b) the interface files 5.21 did not change | **35 files, 0 unexpected differences** (the four changed files are the only differences) |
| (d) heads-up solver without rake, 12 spots, 60 iterations: JavaScript, wasm-simd, wasm-scalar, native (SHA-256 of the saved EM8SOL2 solution) | **12 of 12 identical for each of the four** |
| (e) `tools/fixtures52.js --check` | **26 of 26 fixtures regenerate byte for byte** |
| (f) `tools/js520_identity.js` with the 5.20 web directory: native spec, studyId, exportNative bytes and snapshot of every spot and fixture variant (the tour-5.15 and satellite fixtures included) | **119 of 119 spots identical** |
| (g) `tools/continue520.py`: 5.20 trains half, 5.21 continues, and the other way, against straight through | **24 of 24 identical** (one stopped by its memory budget, as in 5.20); protocols 1 and 3: **4 of 4** |

Nothing differs anywhere. `mwcli` differs from 5.20 in its build identifier only.

## 3. The fixes

| Fix | Test or rule | Result |
|---|---|---|
| 1 | `tests/v521_import.test.js` against the real host: host to page and page to host for a bounty, a future-hands and a satellite-field study, a plain ICM control, the page's own saves unchanged, the derivation equal to the host's, refusals | **5.21: 10 of 10 pass. 5.20: 3 of 10** (the two controls and the own-saves test pass; the six transfers fail with "Native state belongs to a different study" or the host's refusal, and the derivation test fails) |
| 1 | note on that file | the title of its test "the page's own saves keep the bytes of 5.20 ...; a host state saved by the page loads again without the host" claims more than its body checks (the body checks the page's own saves only). The second half is covered by the six transfer tests: the game object that imports the host's state never talks to the host (it reads the header). The title was not changed after the evidence was gathered, because the test files are part of the build identifier |
| 1 | the host's derived identifiers on Windows (`validate_windows521.ps1`, "fixes 5.21") | PowerShell 7 on Linux against the Linux programs: passed; hosted Windows runner (section 5): passed |
| 2 | plan.json "fix2": defect or slow convergence | **slow convergence** (no part of the defect rule triggered); CONVERGENCE-5.21.md, section 1 |
| 3 | `tools/compact_ui521.js` in Chromium (warning shown and hidden, Fast preset with Detailed, a Compact fixture opens with Compact and the warning) | **6 of 6** |
| 3 | the Fast preset fits (plan.json "fix3") | **holds** on 11 of 11 games (largest 4.95 MiB of 48) |
| 4 | the agreement rule A1, A2, A3 (plan.json "fix4") | **agree** on 4 of 4 presets, nine cores (CONVERGENCE-5.21.md, section 3) |
| 4 | the cause rule as written | **holds** on Ks7d2c and Td6s5s; **fails** on Qh8s4d and Jc9c3h (native clause); the cause found afterwards: section 3.2 there |
| 4 | `tests/v521.test.js`: `check64` of every core, `/api/check64` (it changes nothing, A1 against JavaScript), the test options off by default | **5 of 5** |
| small | the 0.15-second test of 5.3: 20 of 20 runs alone, and in the full suite | **20 of 20**; in the full suite: passed |
| small | the corrected comment of `validate_windows520.ps1` is comment-only and the file is the output of `make_script520.py` | **holds** (no line that is not a comment differs; the generator reproduces the file and both 5.20 launchers byte for byte) |

## 4. The 5.21 tree

* **The second build:** 9 of 9 artifacts identical (BUILD-5.21.md).
* **Every self-test** of the 5.21 `mwcli`: 17 of 17 exit 0 (`validation/5.21/selftests-5.21.txt`; `--selftest520` 105 of 105).
* **The regression suite:** **846 tests, 844 passed, 0 failed**, 2 skipped (the 4.9 read-only folder test as root, and the 5.17 OpenCL path: no OpenCL device), with the 5.19 tree at the defaults of the 5.20 tests (`validation/5.21/regression-5.21.tap.gz`). The 846 include the 15 tests new in 5.21 (`v521.test.js`, 5; `v521_import.test.js`, 10).
* **The Windows section** "fixes 5.21" with PowerShell 7.4.6 on Linux against the Linux programs (the other sections
  removed, every helper kept: `validation/5.21/powershell/`): its 7 checks passed.
* **The Windows heads-up host under Wine** (AVX2 build): part of the fix-4 measurement; A1, A2, A3 held.

## 5. Hosted Windows runner

`Run 5.11 to 5.21 validation.bat` itself, with Windows PowerShell 5.1, on a GitHub-hosted runner (workflow
`eightmax-5.21-windows.yml`, run 46718151058, job 142895863222): Windows Server 2025 Datacenter 10.0.26100, AMD EPYC 7763,
4 logical processors, 16 GiB, no NVIDIA device, no OpenCL platform. The archive was the pre-release archive of this
build (`ci/EightMax-5.21-prerelease.zip`, SHA-256 `e34470a6…2675`, build `a03b4ec393af1d3a`): the same programs,
scripts and reference files as the delivered archive, which adds the final documents only.

* **Launcher exit status 0.** The fourteen self-tests of `mwcli.exe` (5.7 to 5.20): every check passed (5.17's
  OpenCL checks skipped: no OpenCL GPU).
* **The script, every section: 480 checks passed, 0 failed, 2 skipped, 0 untested.** The two skips are the CUDA
  section and the OpenCL section of method exact-hu: nothing about a GPU was tested.
* **Section "fixes 5.21": 7 of 7 passed** on Windows: the host's identifiers equal the Linux ones; the page holds
  the import fix and the Compact warning; `/api/check64` answered at every checkpoint, with one thread and with 4;
  A2 (largest |float32 - double| 1.1e-5 points), A1 (the intervals overlap everywhere) and A3 held; the host used its
  AVX2 build, as it will on your PC.
* `EightMax-5.21-results.zip` was written by the launcher.

A hosted runner is a virtual machine: this is evidence about Windows and the Windows programs, not about your PC or
any GPU. (The repository-root workflow "Windows build, release and verification", which tests the 2.9 tree at the
root of the repository, failed on these pushes as it has on every push since before 5.19; it does not test this
release.)

## 6. What is untested

Your PC: Windows 11, the i7-13700F with 24 logical processors, 16 GB, the RTX 4060 Ti (CUDA, and OpenCL for method
exact-hu), the interface on Windows by hand. Everything from 5.11 to 5.21 is in that position.
