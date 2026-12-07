# EightMax 5.29: validation

Build `56cd95a5373d0269`. Development machine: an Ubuntu container with 4 logical processors and 16 GB.
* **Wine:** the Windows programs ran under Wine 9.0 on the same machine (packaging, section 5).
* **Hosted runner:** they also ran on a GitHub-hosted Windows runner after packaging (`WINDOWS-CI-5.29.md`, delivered
  beside the archive).
* **Your PC:** they have not run there.
* **PowerShell:** not installed on this machine, so the Windows scripts ran only on the hosted runner.

## 1. Baseline: 5.28

Before any change, the delivered 5.28 archive was extracted into an empty folder and rebuilt with the toolchain of
BUILD-5.28.md. It gave build `ee17ef09049f0c67` again: the four Windows programs and the offline page are byte-identical
to the delivered ones (`validation/5.29/baseline-5.28.txt`). Then, on that rebuilt 5.28:

* **Every self-test** of the 5.28 `mwcli`: all seventeen exited 0 (`validation/5.29/baseline-selftests-5.28.txt`).
* **The regression suite:** 911 tests, **908 passed, 0 failed, 3 skipped**
  (`validation/5.29/baseline-regression-5.28.tap.gz`), as on 5.28's own delivery. The skips are the three of 5.28: the
  read-only-folder test (root), the OpenCL path (no device) and the Defender tool's check (no PowerShell). Nothing failed, so
  nothing was run again alone.

## 2. Nothing that existed before behaves differently (B0), against 5.28

`validation/5.29/b0_529.sh` compares against the rebuilt 5.28 programs and sources (`validation/5.29/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.29 did not change is the 5.28 file | **1,127 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.28 web against 5.29 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.28 and 5.29 | **24 of 24 compared identical** (one configuration stops by design; the four 5.13 protocols identical) |
| (h) eqtime of 5.29: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models 5.18, pf-5.19-v1, cash-5.20-v1 with and without the straddle, cash-5.27-sl-v1 and cash-5.28-pt-v1, 5.28 against 5.29; and pf-5.29-3w-v1 at first3 = 0 against the 5.18 model, 400 iterations | **10 of 10 identical** |
| (j) the item 16 study of 5.27 | **4 of 4 state bodies identical** across 5.28 and 5.29; the spec written before 5.27 is still refused with its reason |
| (k) every chart library of 5.28 | **5 of 5 byte-identical** in 5.29 |

Every check exited 0. 5.29 refuses nothing new: no old file changes how it loads.

## 3. The changes

| Item | Test | Result |
|---|---|---|
| 0 | the 5.28 validation results from your PC, by the script's own rule | PASSED (PC-RESULTS-CHECK-5.29.md) |
| 7 | the eight pots of the plan are found in the shipped 5.18 charts, with the plan's texts, half-fraction split and first seat to act | pass (`v529`) |
| 7 | the 64 flops redrawn by the plan's rule equal `kit529/flops.json`; sets F and H share no flop | pass (`v529`) |
| 7 | prep writes the specs of every pot (ranges, tree, method); `pf529.js run` trains them with mwcli at 64,000 deals, takes the values, deletes the states, and a rerun is a no-op | pass (`v529`) |
| 7 | the pipeline check: every pot on one flop at the plan's budget as written (16M deals), with the Linux mwcli | every pot solved and valued; the report says NO VERDICT (one flop a pot), as the plan requires; P29 PASS (CONVERGENCE-5.29.md) |
| 7, amendment 1 | pots 1 and 7 at 32M and 100M deals; pot 7 with per-deal against shared streams at 16M; 16M straight through against 8M + 8M continued | 50M vs 100M: 0.27 and 0.58 points; per-deal and shared streams agree (0.33 points apart, the same drift); continuation identical (CONVERGENCE-5.29.md, `validation/5.29/amendment1/`) |
| 7, amendment 1 | per-deal action streams: prep writes them; the same state on 1 and 3 threads (Linux), on 1 and 2 threads (`mwcli.exe` under Wine in packaging, and in `validate_windows529.ps1`) | pass (`v529`; packaging; section "5.29") |
| 7, amendment 1 | the plan carries amendment 1 and no other; the kit's budget is 100M deals; the runtime estimate starts from the 5.26 three-way run of your PC | pass (`v529`; packaging) |
| 7 | the kit's quick mode end to end (prep, solve, report, P29 on six-max 25 bb, range table) | pass on Linux with a limit of 2 (1 solve, 2 threads; 52 s, build `56cd95a5373d0269`); on the hosted runner with `-Threads 2` (WINDOWS-CI-5.29.md) |
| 8 | pf-5.29-3w-v1: first3 required in [−3, 3]; refused without the model; ICM refused; an unknown model names the four models | pass (`v529`) |
| 8 | the correction lowers the first seat's share monotonically in λ, and leaves heads-up pots unchanged | pass (`v529`) |
| 8 | P29 (a), (b), (c) on the four charts | **PASS** (CONVERGENCE-5.29.md; also `v529` on six-max 25 bb) |
| 8 | the chart models of 5.28 (pf-5.19-v1, cash-5.20-v1, cash-5.27-sl-v1, cash-5.28-pt-v1) train to the same values in 5.28 and 5.29 | pass (`v529`, 60 iterations; B0 (i), 400 iterations) |
| 8, 9 | the decision code on synthetic values: λ = 0.3 recovered, H8 PASS, S9 library 5.29; no bias: NOT CONSISTENT; SB-only bias: 5.18 stays first with the "too wide" sentence; missing values or one flop a pot: NO VERDICT | pass (`v529`, 3 tests) |
| 9 | the page carries `pf-5.29-3w-v1` and no library 5.29; the 5.18 libraries stay first and keep their bytes | pass (`v529`; packaging; `validate_windows529.ps1` section "5.29") |
| kit | Node.js pinned by SHA-256; the thread limit; at most 6 solves at a time; resumable; the runtime estimate; the one file to send back; ASCII and CRLF | pass (`v529`) |
| validation | `validate_windows529.ps1` keeps every section of 5.28 and adds "5.29"; `make_script529.py` writes it and the launcher byte for byte; brace balance and lint | pass (`v529`) |

## 4. Regression and self-tests of 5.29

* **The regression suite:** 927 tests, **923 passed, 1 failed, 3 skipped** (`validation/5.29/regression-5.29.tap.gz`).
  * **Failed, then passed alone:** test 520, "5.10 processing modes" (`v510`). In Hybrid mode the two trainers recorded
    different scheduling decisions ("Hybrid" against "CPU after measuring CUDA"). That decision comes from a timed
    throughput measurement, and B0 was running beside the suite at the time. The states of every mode had already
    been checked identical earlier in the same test. Run again alone with the same settings, the file passed **19 of 19**
    (`validation/5.29/regression-5.29-rerun-v510.tap.gz`). 5.29 changes nothing that this test exercises (B0 (b)).
  * **Skipped**, each with its reason, the three of 5.28: the read-only-folder test (this machine runs as root), the
    OpenCL path (no OpenCL device here), and the Defender tool's check (no PowerShell here; it runs in
    `validate_windows529.ps1`).
  * **Included:** the 16 tests of `v529`, among them the 1-against-3-threads state check of the per-deal streams.

* **Self-tests:** all seventeen of the 5.29 `mwcli` exited 0 (`validation/5.29/selftests-5.29.txt`).
* **Reproducible build:** the tree was built twice more from two copies of the source. **9 of 9 artifacts identical**,
  and identical to the development build (`validation/5.29/reproducible-build-5.29.txt`).

## 5. Packaging

`validation/5.29/release529.py --wine` builds the archive, extracts it into an empty folder, and checks the Windows
programs from that copy under Wine 9.0:
* every manifest entry, with nothing unlisted;
* the build fingerprint;
* the self-tests and recorded states of 5.13 to 5.28;
* the 5.29 checks of BUILD-5.29.md (Packaging).

The record of that run, with the archive's SHA-256, is `EightMax-Windows-5.29.identity.json`. It is delivered beside
the archive, because a file cannot hold its own hash.

## Untested

* All of 5.29 on your PC.
* The three-way measurement at its full size: 256 flop solves.
* Everything listed under "untested" in CONVERGENCE-5.29.md.

No percentage of GTO is stated.
