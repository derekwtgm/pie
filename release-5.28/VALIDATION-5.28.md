# EightMax 5.28: validation

Build `ee17ef09049f0c67`. Development machine: an Ubuntu container with 4 logical processors and 16 GB.
* **Wine:** the Windows programs ran under Wine 9.0 on the same machine (packaging, section 5).
* **Hosted runner:** they also ran on a GitHub-hosted Windows runner after packaging (`WINDOWS-CI-5.28.md`, delivered
  beside the archive).
* **Your PC:** they have not run there.
* **PowerShell:** not installed on this machine, so the Windows scripts ran only on the hosted runner.

## 1. Baseline: 5.27

Before any change, the delivered 5.27 archive was extracted into an empty folder and rebuilt with the toolchain of
BUILD-5.27.md: build `d3f1902d4b844639` again. Then, on that rebuilt 5.27:

* **Every self-test** of the 5.27 `mwcli`: all seventeen exited 0 (`validation/5.28/baseline-selftests-5.27.txt`).
* **The regression suite:** 895 tests, 887 passed, 3 skipped, 5 failed (`validation/5.28/baseline-regression-5.27.tap.gz`).
  Each failure was run again alone (`validation/5.28/baseline-5.27.txt`):
  * **4.1 concurrency and 5.10 processing modes:** tests that time a job or race starts. They ran while flop solves
    and builds used all four processors. Alone they passed (4.1: 3 of 3 runs).
  * **5.14, 5.15 and 5.16 against the older programs:** my extraction of the archive dropped the execute bit of
    `validation/5.13` to `5.15/linux-bin/mwcli`, so the spawn was refused (no exit status, 5 ms). With the bit restored
    all three passed. The zip stores those Linux files without the execute bit; they are not used on Windows.

## 2. Nothing that existed before behaves differently (B0), against 5.27

`validation/5.28/b0_528.sh` compares against the rebuilt 5.27 programs and sources (`validation/5.28/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.28 did not change is the 5.27 file | **1,102 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.27 web against 5.28 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.27 and 5.28 | **24 of 24 compared identical** (one configuration stops by design; the four 5.13 protocols identical) |
| (h) eqtime of 5.28: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models pf-5.19-v1, cash-5.20-v1 with and without the straddle (6 and 8 seats), cash-5.27-sl-v1, 5.27 against 5.28; and cash-5.28-pt-v1 with every factor 2.4 against cash-5.20-v1 of 5.27, 400 iterations | **6 of 6 identical** |
| (j) the item 16 study of 5.27 | **4 of 4 state bodies identical** across 5.27 and 5.28; the spec written before 5.27 is still refused with its reason |
| (k) every chart library of 5.27 | **4 of 4 byte-identical** in 5.28 |

Every check exited 0. 5.28 refuses nothing new: no old file changes how it loads.

## 3. The changes

| Item | Test | Result |
|---|---|---|
| 1 | each PC result recomputed by its own rule | PC-RESULTS-CHECK-5.28.md |
| 2 | R2_auto, R2_default, R2_explicit, R2_kept; no rule key on plain studies; every 5.27 choice of plain studies and of explicit default trainers unchanged | pass (`v528`, 6 tests) |
| 2 | the native spec of a page-made raked flop rbes study trains in mwcli (20,000 updates); its state imports into the page; the default-trainer study refuses it | pass (`v528`; under Wine and on the runner in packaging and `validate_windows528.ps1`) |
| 2 | the shipped bundle decides rbes for the native raked heads-up flop study and the default trainer in JavaScript, with reasons | pass (`tools/cash_ui528.js` in Chromium) |
| 3 | G3a: all-2.4 per-type model = cash-5.20-v1 bytes, 6 and 8 seats | pass (`v528`; B0 (i)) |
| 3 | per-type rake at a 3-bet, a single-raised and a limped showdown; cash-5.20-v1 keeps 2.4; refusals (straddle, one number, a factor out of range) | pass (`v528`) |
| 3 | G3b: every library chart loads to its recorded exploitability ≤ 0.002 bb | pass (`v528`) |
| 3 | R3_first on the held-out pot H3 | **PASS** (CONVERGENCE-5.28.md) |
| 3, 4 | in Chromium: Library row 5.28 then 5.20, 5.28 pressed and "shown first", notes name their models, the choice survives a reload, a custom chart takes cash-5.28-pt-v1 and a straddled one cash-5.20-v1, no script error | pass (`tools/cash_ui528.js`, 10 of 10) |
| 3 | the 5.20 browser checks choose the 5.20 library first and still pass | pass (`pf_ui520`, `cash_ui520`) |
| 5 | parser order, default half, `all`, bad values refused; the kits take `-Threads`; ASCII; launchers name the limit; eqtime launchers start eqtime.exe inside it with `--jobs`; the validation launcher restarts itself inside it; the 5.27 kit's pools sum to at most the limit | pass (`v528`, 3 tests) |
| 5 | the 5.27 kit's quick steps with `EIGHTMAX_THREADS=2` on 2 processors and without a limit | **identical results** apart from timings (`validation/5.28/c5/summary.txt`) |
| 5 | the parser and affinity inheritance on Windows | `validate_windows528.ps1` section "5.28"; the runner job runs the quick kit with `-Threads 2` and checks every child's affinity |
| 6 | the 2.9 workflow file is gone from the repository | done |

## 4. Regression and self-tests of 5.28

* **The regression suite:** 911 tests, **908 passed, 0 failed, 3 skipped** (`validation/5.28/regression-5.28.tap.gz`).
  * **Skipped**, each with its reason: the read-only-folder test (this machine runs as root), the OpenCL path (no
    OpenCL device here), and the Defender tool's check (no PowerShell here; it runs in `validate_windows528.ps1`).
  * **Included:** the 16 tests of `v528`, among them the browser check `cash_ui528.js`, and the 5.20 and 5.25 browser
    checks.

* **Self-tests:** all seventeen of the 5.28 `mwcli` exited 0 (`validation/5.28/selftests-5.28.txt`).
* **Reproducible build:** the tree was built twice more from two copies of the source. **9 of 9 artifacts identical**,
  and identical to the development build (`validation/5.28/reproducible-build-5.28.txt`).

## 5. Packaging

`validation/5.28/release528.py --wine` builds the archive, extracts it into an empty folder, and checks the Windows
programs from that copy under Wine 9.0:
* every manifest entry, with nothing unlisted;
* the build fingerprint;
* the self-tests and recorded states of 5.13 to 5.27;
* the 5.28 checks of BUILD-5.28.md (Packaging).

The record of that run, with the archive's SHA-256, is `EightMax-Windows-5.28.identity.json`. It is delivered beside
the archive, because a file cannot hold its own hash.

## Untested

* All of 5.28 on your PC.
* Whether the default thread limit stops the restarts.
* The trainer rule for page-made studies on Windows beyond the one spec trained in packaging and validation.
* Everything listed under "untested" in CONVERGENCE-5.28.md.

No percentage of GTO is stated.
