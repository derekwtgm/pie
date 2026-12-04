# EightMax 5.25: validation

Build `4479fa8a974291e7`. Development machine: Ubuntu container, 4 logical processors, 16 GB. Windows programs:
under Wine 9.0 on the same machine (packaging, section 6), and on a GitHub-hosted Windows runner after packaging
(`WINDOWS-CI-5.25.md`, delivered beside the archive). **Not on your PC.** PowerShell is not installed on this machine
(installing it was not permitted), so unlike 5.24 the Windows script did not run with PowerShell on Linux; the hosted
runner is the only place it ran.

## 1. Baseline: 5.24

The delivered 5.24 archive (`release-5.24/EightMax-Windows-5.24.zip`) was extracted into an empty folder and rebuilt
with the toolchain of BUILD-5.24.md before any change: **9 of 9 fingerprints of BUILD-5.24.md identical**,
`verify_build.js` found build `78d3759b04b55a3b` everywhere. Then, on that rebuilt 5.24:

* **every self-test** of the 5.24 `mwcli`: all seventeen exit 0;
* **the regression suite**: 869 results. In the main run 860 passed; the 5 failures were all environmental and pass
  when run again: three tests whose programs lost their execute bit when the archive was extracted
  (`validation/*/linux-bin`, fixed with `chmod +x`), two timing tests (the 5.1 crossover, the 5.10 processing modes)
  that ran while the machine had 7 processes on 4 logical processors (`validation/5.25/regress-524-rerun*.tap`). The
  remaining skips: running as root (4.9 read-only folder), no OpenCL device (5.17), no PowerShell.

5.24 has not run on your PC; the one validation launcher of 5.25 covers it.

## 2. Nothing that existed before behaves differently (B0), against 5.24

`validation/5.25/b0_525.sh`, every comparison against the rebuilt 5.24 programs and sources (`validation/5.25/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs, every output of 5.25 against 5.24 | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file 5.25 did not change is the 5.24 file | **1,050 files identical, 0 unexpected differences** (the changed or new files are those of BUILD-5.25.md) |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.24 web against 5.25 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.24 and 5.25 | **24 of 24 compared identical** (one configuration stops by design; the four 5.13 protocols identical) |
| (h) the 5.25 eqtime (two runner modes added): the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |

Every check exited 0. The one interface change, BB in the First in
row, is not a training or format change; section 3 covers it.

## 3. The changes

| Item | Test | Result |
|---|---|---|
| 1 | `tests/v520_hu.test.js` C1(d): the agreement rules A1, A1r, A2, A3 at 100 and 1,000 iterations, with and without rake; a fed disagreement is rejected | pass; **20 of 20** separate runs (`validation/5.25/c1d/new.txt`); the old check 13 of 20 (`old.txt`) |
| 2 | R0: your PC's 5.23 NashConv bit for bit at its deal counts | **9 of 9** (6 rbes, 3 default) |
| 2 | `eqtime --unit525u` on 5145 at 1,000,000 deals gives the recorded bits; 0 deals refused; the three `candidateBitsDev` equal the traces | pass (`v525`) |
| 3 | the 40 kit specs are `games516.js spec` output; `eqtime --unit525` writes 3 rows (rbes and default at the time, default at rbes's deals) | pass (`v525`) |
| 3 | the development run: 240 rows, 0 errors, 0 at the table limit | CONVERGENCE-5.25.md, section 3 |
| 4 | `mwcli --memory523` on the 5.22 runs and two preflop fixtures | CONVERGENCE-5.25.md, section 4 |
| 5 | the chart library: BB's range shown after the small blind raises, at six-max and eight-max, every depth; seven-handed names unchanged | pass (`v525`) |
| 5 | the page in Chromium (`tools/pf_ui525.js`): six checks at eight-max and six at six-max (BB last in the First in row, disabled, with its note; clicking it changes nothing; BB's range after the small blind raises), and no page error | **13 of 13 checks** (`v525`) |
| 6 | `WINDOWS-CI-5.24.md` and `DEFENDER-REPORT-5.25.md` in the release; the 5.23 kit accepts 5.25 | pass (`v525`, `v524`) |
| all | the launchers and `validate_windows525.ps1` are those `make_script525.py` writes; the plan ships; the version is 5.25 | pass (`v525`) |

## 4. The 5.25 tree

* **The second build:** 9 of 9 artifacts identical in two more directories, and identical to the development tree's
  build (`validation/5.25/reproducible-build-5.25.txt`).
* **Every self-test** of the 5.25 `mwcli`: **all seventeen exit 0** (4.7, 4.8, 4.9, 5.7, 5.7.1, 5.8 to 5.18, 5.20),
  0 checks failed (`validation/5.25/selftests-5.25.txt`).
* **The regression suite** (`validation/5.25/regression-5.25.tap.gz`): **883 test results, 880 passed, 0 failed,
  3 skipped.** Skipped: the 4.9 read-only folder test (running as root), the 5.17 OpenCL path (no OpenCL device), the
  5.24 Defender tool test T5 (no PowerShell). C1(d), which failed intermittently in 5.22 to 5.24, now checks the
  agreement rules and passed. A first full run on this build was cut off at 549 results when the container
  restarted (no failure up to there); the run recorded here was started again from the beginning.

* **A first candidate was not released** (build `f4b181cd8a2a164f`): its regression run had one failure out of 883
  results, the 5.12 Chromium comparison of the eight-max chart views with the 5.11 page, which the new BB button
  changes on purpose (BUILD-5.25.md). The test now takes out exactly that button and its note. Everything in this
  file was run on `4479fa8a974291e7`; the candidate's records are in `validation/5.25/candidate-f4b181/`.

## 5. The Windows script

`validate_windows525.ps1` (2,457 lines, 41 sections) is generated by `make_script525.py` and checked by `v525` against
its output; its section "5.25" checks BB in the First in row of the shipped page, the files of item 6 and the kit
files. It was **not run with PowerShell here** (section 1); it ran on the hosted Windows runner (`WINDOWS-CI-5.25.md`).

## 6. Packaging under Wine

`validation/5.25/release525.py --wine` builds the archive and then checks the Windows programs extracted from it under
Wine 9.0 (step 3): every check of 5.24, plus the shipped page shows BB in the First in row, disabled, with the note,
and `WINDOWS-CI-5.24.md` and `DEFENDER-REPORT-5.25.md` are in the extracted folder. The Defender tool's `-CheckOnly`
needs PowerShell and is recorded as not run. The result of every check is in `EightMax-Windows-5.25.identity.json`,
beside the archive. Wine is not Windows; the hosted runner and your PC are the Windows evidence.

## 7. What is untested

Your PC: Windows 11, the i7-13700F with 24 logical processors, 16 GB, the RTX 4060 Ti; 5.24 and 5.25 have not run
there. The two 5.25 kits at full length on Windows (the hosted runner runs their quick forms, which decide nothing).
rbes-5.25-uniform on the 20 seeds (part 2 of the fix rule). Detailed memory on the six preflop fixtures not measured.
