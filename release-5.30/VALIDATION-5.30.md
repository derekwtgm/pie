# EightMax 5.30: validation

Build `87b7251e9c99653f`. Development machine: an Ubuntu container with 4 logical processors and 16 GB.
* **Wine:** the Windows programs ran under Wine 9.0 on the same machine (packaging, section 5).
* **Hosted runner:** they also ran on a GitHub-hosted Windows runner after packaging (`WINDOWS-CI-5.30.md`, delivered
  beside the archive).
* **Your PC:** they have not run there.
* **PowerShell:** not installed on this machine, so the Windows scripts ran only on the hosted runner.

## 1. Baseline: 5.29

Before any change, the delivered 5.29 archive was extracted into an empty folder and rebuilt with the toolchain of
BUILD-5.29.md. It gave build `56cd95a5373d0269` again. The four Windows programs and the offline page are
byte-identical to the delivered ones (`validation/5.30/baseline-5.29.txt`). Then, on that rebuilt 5.29:

* **Every self-test** of the 5.29 `mwcli`: all seventeen exited 0 (`validation/5.30/baseline-selftests-5.29.txt`).
* **The regression suite:** 927 tests, **922 passed, 2 failed, 3 skipped**
  (`validation/5.30/baseline-regression-5.29.tap.gz`).
  * **Failed, then passed alone** (`validation/5.30/baseline-regression-5.29-rerun.tap.gz`, 2 of 2 passed). The full run
    shared the machine's 4 processors with the 131 flop solves of item 11.
    * Test 496, "5.1 crossover inside one job" (`v51`), chose the CPU for every batch. That choice comes from measured
      timings, and the test is listed in `source/tests/load_sensitive.json`.
    * Test 520, "5.10 processing modes" (`v510`), failed as in the 5.29 regression: "Hybrid" against "CPU after
      measuring CUDA", a timed throughput decision.

    These are the unchanged 5.29 programs.
  * **Skipped**, each with its reason, the three of 5.29:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no device);
    * the Defender tool's check (no PowerShell).

## 2. Nothing that existed before behaves differently (B0), against 5.29

`validation/5.30/b0_530.sh` compares against the rebuilt 5.29 programs and sources (`validation/5.30/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.30 did not change is the 5.29 file. The web sources are all among them | **1,134 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.29 web against 5.30 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.29 and 5.30 | **24 of 24 compared identical**. One configuration stops by design; the four 5.13 protocols are identical |
| (h) eqtime of 5.30: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models, 5.29 against 5.30, 400 iterations: 5.18, pf-5.19-v1, cash-5.20-v1 with and without the straddle, cash-5.27-sl-v1, cash-5.28-pt-v1 and pf-5.29-3w-v1; also pf-5.29-3w-v1 at first3 = 0 against the 5.18 model | **11 of 11 identical** |
| (j) the item 16 study of 5.27 | **4 of 4 state bodies identical** across 5.29 and 5.30. The spec written before 5.27 is still refused with its reason |
| (k) every chart library of 5.29 | **5 of 5 byte-identical** in 5.30 |
| (l) the 5.29 three-way kit | **7 of 7 files byte-identical** in 5.30 |

Every check exited 0. 5.30 refuses nothing new: no old file changes how it loads.

## 3. The changes

| Item | Test | Result |
|---|---|---|
| 0 | the 5.29 validation results from your PC, by the script's own rule | PASSED (PC-RESULTS-CHECK-5.30.md) |
| plan | the plan is in the release folder with no amendment | pass (`v530`; packaging) |
| 10 | the exact flop equity against a brute-force enumeration of every runout and opponent combo (two ranges, two flop classes) | pass, 2.2e-16 (`v530`) |
| 10 | P10 from the stored equities: the all-flop average is the preflop tables | **PASS** (1.97e-6; `v530`) |
| 10 | the pools: the 1,591 classes outside the 164 reference flops, split 796 / 795 by the keys of seed 5300001 | pass (`v530`) |
| 10 | the weighted k-medoids: no single swap lowers the objective; every flop goes to its nearest set flop; the weights add up to 22,100 | pass (`v530`) |
| 10 | the k-medoids of the plan, run again from the stored equities, gives `kit530/flopset.json` bit for bit | pass (`v530`) |
| 10 | `kit530/flopset.json`: two disjoint sets of 64 flops of the two pools, whole weights, none of the 164 reference flops; S10 not met, so K* = 64; its SHA-256 pinned | pass (`v530`; packaging; `validate_windows530.ps1` section "5.30") |
| 11 | set-5.30-v1 with weight 1 is the aggregation of 5.26 | pass (`v530`) |
| 11 | the jobs are P11 (draw 1 of A, B and H) and the 128 set flops; the 5.26 refs and flops keep their SHA-256 | pass (`v530`) |
| 11 | from the stored solves: P11 holds, and V11, A11, the MSEs and the values are those of the report | pass (`v530`) |
| 11 | the diagnostic after item 11, recomputed from the stored equities and solves | pass (`v530`) |
| 12 | `EXTENSION-PROPOSAL-5.30.md` is in the folder if and only if item 11 passed | pass (packaging) |
| values only | the chart libraries of 5.18, 5.19, 5.20 and 5.28 keep their bytes; no library, chart model or correction table of 5.30 | pass (`v530`; B0 (k); packaging; section "5.30") |
| B0 | every chart model of 5.29 trains to the same bytes (60 iterations), and the page sources are those of 5.29 | pass (`v530`) |
| kit 5.29 | shipped byte for byte | pass (B0 (l); packaging; section "5.30") |
| validation | `validate_windows530.ps1` keeps every section of 5.29 and adds "5.30"; the static checks of 5.20 (balance, syntax older PowerShell lacks, undefined names) | pass (`v520_win`) |
| validation | `make_script530.py`, run on a tree holding only the 5.29 script, the 5.29 launcher and the flop set, writes `validate_windows530.ps1` and the launcher byte for byte | pass (run by hand on this machine; not in the regression suite) |

## 4. Regression and self-tests of 5.30

* **The regression suite:** 939 tests, **935 passed, 1 failed, 3 skipped** (`validation/5.30/regression-5.30.tap.gz`).
  * **Failed, then passed alone:** test 520, "5.10 processing modes" (`v510`), the same way as in the 5.29 regression and
    the 5.29 baseline: "Hybrid" against "CPU after measuring CUDA", a scheduling decision from a timed throughput
    measurement. B0, the reproducible build and the self-tests ran beside the suite. Run again alone with the same
    settings, the file passed **19 of 19** (`validation/5.30/regression-5.30-rerun-v510.tap.gz`). 5.30 changes nothing
    that this test exercises (B0 (b)).
  * **Skipped**, each with its reason, the three of 5.29:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no OpenCL device here);
    * the Defender tool's check (no PowerShell here; it runs in `validate_windows530.ps1`).
  * **Included:** the 12 tests of `v530`, all passed. Among them are P10 and the rebuild of the shipped set from the
    stored equities, item 11 recomputed from the stored solves, and the comparison of every chart model with 5.29.

* **Self-tests:** all seventeen of the 5.30 `mwcli` exited 0 (`validation/5.30/selftests-5.30.txt`).
* **Reproducible build:** the tree was built twice more from two copies of the source. **9 of 9 artifacts identical**,
  and identical to the development build (`validation/5.30/reproducible-build-5.30.txt`).

## 5. Packaging

`validation/5.30/release530.py --wine` builds the archive, extracts it into an empty folder, and checks the Windows
programs from that copy under Wine 9.0:
* every manifest entry, with nothing unlisted;
* the build fingerprint;
* the self-tests and recorded states of 5.13 to 5.29;
* the 5.30 checks of BUILD-5.30.md (Packaging).

The record of that run, with the archive's SHA-256, is `EightMax-Windows-5.30.identity.json`. It is delivered beside
the archive, because a file cannot hold its own hash.

## Untested

* All of 5.30 on your PC.
* Everything listed under "untested" in CONVERGENCE-5.30.md.

No percentage of GTO is stated.
