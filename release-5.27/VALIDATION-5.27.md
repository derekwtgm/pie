# EightMax 5.27: validation

Build `d3f1902d4b844639`. Development machine: an Ubuntu container with 4 logical processors and 16 GB. The Windows
programs ran under Wine 9.0 on the same machine (packaging, section 6), and on a GitHub-hosted Windows runner after
packaging (`WINDOWS-CI-5.27.md`, delivered beside the archive). **They have not run on your PC.** PowerShell is not
installed on this machine, so the Windows script ran only on the hosted runner.

## 1. Baseline: 5.26

Before any change, the delivered 5.26 archive was extracted into an empty folder and rebuilt with the toolchain of
BUILD-5.26.md: **all 9 fingerprints of BUILD-5.26.md were identical**, build `e9f3f2b92495fd33`. Then, on that rebuilt
5.26:

* **Every self-test** of the 5.26 `mwcli`: all seventeen exited 0 (`validation/5.27/baseline-selftests-5.26.txt`).
* **The regression suite**: 889 results, 883 passed, 3 skipped, 3 failed
  (`validation/5.27/baseline-regression-5.26.tap.gz`). The three failures are tests that time a job or pick a
  route from measured speed:
  * 4.4, the eight-handed range-sampled partial estimate, which has a time budget;
  * 5.1, the crossover inside one job;
  * 5.10, rbes beside the CUDA scoring route.

  They ran while flop solves were using all four processors. The other jobs were then paused and each test run alone
  5 times: **15 of 15 passed** (`validation/5.27/baseline-flaky-idle.txt`).

## 2. Nothing that existed before behaves differently (B0), against 5.26

`validation/5.27/b0_527.sh` compares every check against the rebuilt 5.26 programs and sources
(`validation/5.27/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.27 did not change is the 5.26 file | **1,109 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.26 web against 5.27 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.26 and 5.27 | **24 of 24 compared identical** (one configuration stops by design; the four 5.13 protocols identical) |
| (h) eqtime of 5.27: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models `pf-5.19-v1` and `cash-5.20-v1`, 5.26 against 5.27, 400 iterations | **4 of 4 identical** |
| (j) item 16: the raked three-seat river study with unequal earlier contributions | **4 of 4 state bodies identical** across 5.26 and 5.27. The spec written by 5.26 is **refused by 5.27** (exit 1, the reason of BUILD-5.27.md) and writes no state |

Every check exited 0. Check (j) is the rule "old files still load, or are refused with a reason". The only file that
5.27 refuses is the one item 16 asks it to check: a base-1 or base-3 cash spec with unequal earlier contributions,
which cannot be checked without them. Opening the spot in the 5.27 page rebuilds it with them.

## 3. The changes

| Item | Test | Result |
|---|---|---|
| 16 | the spec carries `potInputs` outside the studyId (the studyId of 5.26 is kept) | pass (`v527`) |
| 16 | `mwcli` loads the spec with `potInputs`; it refuses the spec without them, a terminal whose pot was changed by 0.5, contributions swapped between seats, a wrong number of seats and a negative common pot | pass (`v527`) |
| 16 | `potInputs` do not change training: a continued state equals a straight run | pass (`v527`; B0 (j)) |
| 13 b | `cash-5.27-sl-v1`: the blinds may limp a straddled pot; `cash-5.20-v1` keeps its tree; refused without a straddle | pass (`v527`) |
| 11, 13 a | growth factor and straddled-pot measurements | CONVERGENCE-5.27.md, sections 1 and 3 |
| 12 | rule P0, plus the pipeline on 2 flops end to end | pass (CONVERGENCE-5.27.md, section 2); **R12_1 waits for the PC** |
| 14 | gate G14, then rules R14_1 to R14_3 on the development machine's rungs | CONVERGENCE-5.27.md, section 4 |
| 15 | raked heads-up solves at full precision: rules A1r to A4, 8 of 8 | pass (CONVERGENCE-5.27.md, section 5) |
| all | the PC kit pins Node.js 22.23.5 by its SHA-256, runs at most 6 flop solves at a time, and calibrates before item 14 | pass (`v527`) |

## 4. The 5.27 tree

* **The second build:** 9 of 9 artifacts identical in two more directories, and identical to the development tree's
  build (`validation/5.27/reproducible-build-5.27.txt`).
* **Every self-test** of the 5.27 `mwcli`: **all seventeen exited 0**, with 0 checks failed
  (`validation/5.27/selftests-5.27.txt`).
* **The regression suite** (`validation/5.27/regression-5.27.tap.gz`): **895 results, 892 passed, 0 failed,
  3 skipped.** Skipped: the 4.9 read-only folder test (it runs as root here), the 5.17 OpenCL path (no OpenCL device)
  and the 5.24 Defender tool test T5 (no PowerShell).
* **An earlier candidate was not released** (build `5e8657078da5bc04`, its records in
  `validation/5.27/candidate-5e8657078da5bc04/`). It passed the same checks: 17 of 17
  self-tests, B0 all identical, a reproducible build, and a regression run of 889 passed, 3 skipped and 3 failed. The
  3 failures were timing tests run beside four flop solves, and each passed 5 of 5 when run alone. Then the limped-pot
  solves turned out to need about 7 GB, and the PC kit was changed to solve them one at a time (BUILD-5.27.md). That
  changed three files and the build. **Every check in sections 2 and 4 was run again on `d3f1902d4b844639`.** The
  measurements of items 11 to 15 ran with the programs of `5e8657078da5bc04`. Their engine, interface and measurement
  tools are the same bytes in both builds: only `tools/pc527.js`, `tests/v527.test.js` and `tools/plan-5.27.json`
  differ.

## 5. The Windows script

`validate_windows527.ps1` has 43 sections and is generated by `make_script527.py`: the 42 sections of 5.26 plus
"5.27". The section "5.27" checks five things:

* `mwcli.exe` refuses the item 16 spec written before 5.27 and trains the 5.27 one;
* the shipped page carries `potInputs` and `cash-5.27-sl-v1`;
* the chart libraries keep their bytes;
* the PC kit is complete;
* the plan and the reports are present.

It was **not run with PowerShell here**; it ran on the hosted Windows runner (`WINDOWS-CI-5.27.md`).

## 6. Packaging under Wine

`validation/5.27/release527.py --wine` builds the archive and checks the Windows programs extracted from it under
Wine 9.0. It runs every check of 5.26, plus these:

* the shipped `mwcli.exe` refuses the old item 16 spec and trains the new one;
* the shipped page carries `potInputs` and `cash-5.27-sl-v1`;
* the chart libraries keep their bytes;
* the PC kit is complete.

The results are in `EightMax-Windows-5.27.identity.json`, beside the archive. Wine is not Windows.

To keep the archive under the 100 MB limit of the repository, files that nothing in the archive reads go into
`EightMax-5.27-evidence-beside.zip`, beside it (`validation/5.27/beside-the-archive.txt`). These are the Linux `mwcli`
of 5.18 to 5.26 (Windows cannot run them, and no test reads them) and the two benchmark tarballs of 5.26. Their SHA-256
values are in the identity file, and the archive extracts into the same `EightMax` folder. The regression suite and B0
ran with those files in the tree.

## 7. What is untested

* **Your PC:** Windows 11, the i7-13700F with 24 logical processors, 16 GB and the RTX 4060 Ti. 5.26 and 5.27 have not
  run there.
* **The verdicts that wait for `Run 5.27 cash checks on this PC.bat`:**
  * item 12 (R12_1);
  * item 14 for rbes beyond 40M deals (R14_1 and R14_2 for rbes, and R14_3 beyond 40M);
  * item 11 for the limped pot (R11).

  They are listed in FINAL-REPORT-5.27.md.
