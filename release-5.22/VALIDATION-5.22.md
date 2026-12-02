# EightMax 5.22: validation

Build `f238e05a4e03243f`. Development machine: Ubuntu 24.04 container, 4 logical processors, 15 GiB (AVX2 and FMA).
Windows programs: under Wine 9.0 on the same machine, and on a GitHub-hosted Windows runner (section 6). Not on your
PC.

## 1. Baseline: 5.21

The 5.21 source was taken from the delivered archive on branch `ccr-17f14d5d-xtmb5w`
(`release-5.21/EightMax-Windows-5.21.zip`, the archive its identity file names), extracted into an empty folder and
rebuilt with the toolchain of BUILD-5.21.md before any change:

* **Artifacts: byte-identical.** `EightMax.exe` `dd967d29…`, `mwcli.exe` `213cd0c5…`, `gpustress.exe` `20c7807a…`,
  `eqtime.exe` `692f87a1…`, `EightMax-Offline.html` `87a26e1c…`, the four Linux programs of `release-5.21/linux-bin`
  too; `verify_build.js` found build `a03b4ec393af1d3a` everywhere.
* **Every self-test** of the rebuilt `mwcli` (4.7, 4.8, 4.9, 5.7, 5.7.1, 5.8 to 5.18, 5.20; seventeen): **all exit 0**
  (`validation/5.22/baseline/selftests-5.21.txt`).
* **The regression suite** (in two parts: a container restart stopped the first part after `v51`; the second part
  ran the rest; `validation/5.22/baseline/regression-5.21-part*.tap.gz`): **859 test results, 854 passed, 2 failed,
  3 skipped.** **Both failures passed when run again alone** (`validation/5.22/baseline/rerun-alone-5.21.tap`): the
  5.14 comparison with the unchanged 5.13 program (the 5.13 Linux program in `validation/5.13` had lost its executable
  bit in my extraction; with the bit set it passes) and the 5.20 heads-up native-against-JavaScript check (passes
  alone; it shared the machine with the baseline rebuild). Skipped: the 4.9 read-only folder test (running as root),
  the 5.17 OpenCL path (no OpenCL device), and the 5.20 test against the 5.19 programs, which looks for the 5.19 tree
  at a fixed path; with that path linked to the 5.19 tree it **passed** alone
  (`validation/5.22/baseline/skipped-test-run-5.21.tap`).

Your PC passed 5.21 (495 passed, 0 failed). Nothing in the baseline was a mismatch that needed reporting before work
started.

## 2. Nothing that existed before behaves differently (B0), against 5.21

`validation/5.22/b0_522.sh`, every comparison against the unchanged 5.21 programs and sources
(`validation/5.22/b0/`). A study without a trainer setting is every study, fixture and file made before 5.22.

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs, every output of 5.22 against 5.21 | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) interface files that 5.22 did not change are the 5.21 files | **35 files, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** to the stored fixtures |
| (f) JavaScript engine, 5.21 web against 5.22 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.21 and 5.22 | **24 of 24 compared identical** (one configuration stops by design; the four 5.13 protocols identical) |

Every check exited 0 (`validation/5.22/b0/summary.txt`).

## 3. The three items

| Item | Test or rule | Result |
|---|---|---|
| 1 | `tests/v522.test.js` (10 tests): the choice A1 to A7 and M1 in `EM.chooseTrainer`, explicit settings both ways, refusals keep the default and say so, legacy studies and every shipped fixture keep the default trainer and their bytes, a spec without an estimator key is the 5.21 spec, the host's rbes identifier round trip against the real host, 5.21's page refuses a 5.22 rbes state | **10 of 10** in the full suite |
| 1 | M1 (memory on 16 GB) and M2 (table limit), 96 runs (CONVERGENCE-5.22.md 1.3) | M2 **holds**; M1 rbes against default **holds** (+2.5 MiB at most); the 8 GiB projection **fails above 1,536 MiB** for both trainers, so Automatic does not choose rbes above 1,536 MiB |
| 1 | information: Detailed and Ranked with rbes | first pair only (rbes 10.0 GiB peak with Detailed, default 6.5 GiB), then stopped; the default trainer is kept with groups |
| 1 | Windows reference files (`validation/5.22/windows`): rbes and default states of the reference study, a frozen rbes batch with 1 and 4 threads, the host's identifiers | recorded from the Linux build; reproduced by PowerShell on Linux (section 5) and on the hosted Windows runner (section 6) |
| 2 | `eqtime rbes-long --quick`: L1 self-check against the 5.13 Linux build | **12 of 12 identical**, Linux and the Windows `eqtime.exe` under Wine (folder name with a space); resume and refusal of another plan tested under Wine |
| 2 | the 64 s and 256 s comparison | **not run here**: it runs on your PC (CONVERGENCE-5.22.md 2.4) |
| 3 | `tools/ui522.js` in Chromium (`validation/5.22/ui522.json`, screenshots) | **13 of 13**: one table of names; six-max chart UTG, HJ, CO, BTN, SB, BB in order; UTG acts first; fold passes to HJ; straddle: seat 0 (UTG) posts 2 bb, HJ acts first, then CO; dashboard, native report, JavaScript report and exported file name the same seats; a six-seat fixture stored as "MP" shows UTG with its bytes unchanged; the trainer line of form and result; no page errors |
| 3 | `tests/v522.test.js`: the native table equals the page's table for 2 to 8 seats; stored names map when shown; the straddle order in the chart model | in the 10 above |
| 3 | names of 3, 4, 5, 7, 8 seats | unchanged (RELEASE-5.22.md, table) |

## 4. The 5.22 tree

* **The second build:** 9 of 9 artifacts identical, from a second copy of the source in another directory
  (`validation/5.22/reproducible-build-5.22.txt`).
* **Every self-test** of the 5.22 `mwcli`: **all seventeen exit 0** (4.7, 4.8, 4.9, 5.7, 5.7.1, 5.8 to 5.18, 5.20), every check passed (`validation/5.22/selftests-5.22.txt`).
* **The regression suite:** **856 tests, 854 passed, 0 failed, 2 skipped** (the 4.9 read-only folder test, running as root; the 5.17 OpenCL path, no OpenCL device). The 5.20 test against the 5.19 programs ran (the 5.19 tree linked at its fixed path) and passed (`validation/5.22/regression-5.22.tap.gz`).
* **A first candidate was not released** (build `b6dfb882e34eb517`, BUILD-5.22.md): its suite failed 3 tests (856,
  850 passed, 3 failed, 3 skipped): the two fixture-regeneration tests, because the Automatic setting had been put in
  the example the generators share, and the eqtime test, which counts the spec files (5.22 adds 61). B0 (e) failed for
  the first reason. Both were corrected and everything was run again (`validation/5.22/first-candidate/`).

## 5. The Windows script with PowerShell on Linux

`validate_windows522.ps1` with PowerShell 7.4.6 on Linux against the Linux programs, sections "environment" and
"5.22" kept, every helper kept (`validation/5.22/powershell/`): **8 of 8 passed** (the other sections were removed for
this run, so the script lists them as untested and exits 1; that is the design of the partial run). The section
"5.22": the page's table of names; the six seat names in `mwcli`'s exported report; the trainer rule in the page;
rbes and default states equal to the Linux states; the frozen batch with 1 and 4 threads; `EightMax`'s rbes
identifier equal to the page's and the default identifier of 5.21; L1 12 of 12.

## 6. Hosted Windows runner

Workflow `eightmax-5.22-windows.yml`, run 46810820028, job 143220268120, commit `381f5ee`, the pre-release archive of
build `f238e05a4e03243f` (`ci/EightMax-5.22-prerelease.zip`, SHA-256
`9280b1412cdaf94edeb9d8d79a81c550fe9689cd537002e93474d09842d32ef9`). Windows Server 2025 Datacenter 10.0.26100, Intel
Xeon 6973P-C, 4 logical processors, 16 GiB, Windows PowerShell 5.1.

* `Run 5.11 to 5.22 validation.bat`: **exit 0**. The fourteen self-tests of `mwcli.exe`: every check passed. The
  script, every section: **487 passed, 0 failed, 2 skipped, 0 untested** (the skips: the CUDA section and the OpenCL
  section of method exact-hu; no GPU on the runner).
* Section "5.22": **7 of 7 passed** (the table of names in the page; UTG, HJ, CO, BTN, SB, BB in `mwcli.exe`'s report;
  the trainer rule in the page; the rbes and default states equal to Linux; the frozen batch with 1 and 4 threads;
  `EightMax.exe`'s identifiers, rbes `ecbe5cecfb9fd704` equal to the page's, default `45d260a84136ed68` equal to 5.21;
  L1 12 of 12 in 191 s) and the information line (224 MiB, 4 threads: peak 355.4 MiB default, 357.2 MiB rbes).
* The delivered archive ran afterwards: WINDOWS-CI-5.22.md.

A hosted runner is a virtual machine: this is evidence about Windows and the Windows programs, not about your PC or
any GPU.

## 7. What is untested

Your PC: Windows 11, the i7-13700F with 24 logical processors, 16 GB, the RTX 4060 Ti, the interface on Windows by
hand. The 64 s and 256 s comparison (item 2) runs there or nowhere. Memory of rbes and the default trainer at budgets
above 224 MiB was projected, not measured. Detailed and Ranked groups with rbes beyond one pair.
