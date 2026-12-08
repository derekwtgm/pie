# EightMax 5.31: validation

Build `bdf1064554ad8e33`. Development machine: an Ubuntu container with 4 logical processors and 16 GB.
* **Wine:** the Windows programs ran under Wine 9.0 on the same machine (packaging, section 5).
* **Hosted runner:** whether they also ran on a GitHub-hosted Windows runner is in `WINDOWS-CI-5.31.md`, delivered
  beside the archive. The hosted run of 5.30 never started (`WINDOWS-CI-5.30.md`).
* **Your PC:** they have not run there.
* **PowerShell:** not installed on this machine, so the Windows scripts have not run anywhere yet unless the hosted run
  did.

## 1. Baseline: 5.30

Before any change, the delivered 5.30 archive was extracted into an empty folder and rebuilt with the toolchain of
BUILD-5.30.md. It gave build `87b7251e9c99653f` again. The four Windows programs and the offline page are
byte-identical to the delivered ones (`validation/5.31/baseline-5.30.txt`). Then, on that rebuilt 5.30:

* **Every self-test** of the 5.30 `mwcli`: all seventeen exited 0 (`validation/5.31/baseline-selftests-5.30.txt`).
* **The regression suite:** 939 tests, **936 passed, 0 failed, 3 skipped**
  (`validation/5.31/baseline-regression-5.30.tap.gz`). It shared the machine with the 131 flop solves of item 4.
  * **Skipped**, each with its reason, the three of 5.30:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no device);
    * the Defender tool's check (no PowerShell).

## 2. Nothing that existed before behaves differently (B0), against 5.30

`validation/5.31/b0_531.sh` compares against the rebuilt 5.30 programs and sources (`validation/5.31/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.31 did not change is the 5.30 file. The web and native sources are all among them | **1,137 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.30 web against 5.31 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.30 and 5.31 | **24 of 24 compared identical**. One configuration stops by design; the four 5.13 protocols are identical |
| (h) eqtime of 5.31: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models, 5.30 against 5.31, 400 iterations: 5.18, pf-5.19-v1, cash-5.20-v1 with and without the straddle, cash-5.27-sl-v1, cash-5.28-pt-v1 and pf-5.29-3w-v1; also pf-5.29-3w-v1 at first3 = 0 against the 5.18 model | **11 of 11 identical** |
| (j) the item 16 study of 5.27 | **4 of 4 state bodies identical** across 5.30 and 5.31. The spec written before 5.27 is still refused with its reason |
| (k) every chart library of 5.30 | **5 of 5 byte-identical** in 5.31 |
| (l) the 5.29 three-way kit | **7 of 7 files byte-identical** in 5.31 |
| (m) new: flopset-5.30-v1 (`tools/kit530/flopset.json`) and `tools/pf530.js` | **2 of 2 byte-identical** in 5.31 |

Every check exited 0. 5.31 refuses nothing new: no old file changes how it loads.

## 3. The changes

| Item | Test | Result |
|---|---|---|
| plan | the plan is in the release folder, committed before any equity was read or flop solved, with no amendment | pass (`v531`; packaging) |
| inputs | the stored exact equities of 5.30: 20 flop classes (seed 5310001) recomputed, every number bit for bit, for the benchmark and the generality ranges | **PASS**, 0 numbers different (`v531`; `item10/spotcheck-*.json`) |
| 1 | the four strata partition the 1,755 flop classes by their texture tags; raw weights 3,796, 1,144, 10,296 and 6,864 | pass (`v531`) |
| 1 | the flops of each stratum are the largest-remainder apportionment written in the plan | pass (`v531`) |
| 1 | the pools of 5.30, by stratum: paired 151 / 142, monotone 142 / 142, two-tone 390 / 387, rainbow 113 / 124 candidates | pass (`v531`) |
| 1 | the k-medoids inside a population is that of 5.30 when the population is every flop, and ends where no single swap helps | pass (`v531`) |
| 1 | on the real embedding: within every stratum of both sets no single swap lowers the stratum's objective; as one stratum, the code gives flopset-5.30-v1 of every size bit for bit | pass (`v531`) |
| 1 | `kit531/flopset.json`: two disjoint sets of 64 flops of the two pools, the flops of each stratum, each stratum weighing its raw weight, none of the 164 reference flops; S10 not met, so K* = 64; its SHA-256 pinned | pass (`v531`; packaging; `validate_windows531.ps1` section "5.31") |
| 2 | P10 from the stored equities, and `tools/pf531.js sets` run again gives `kit531/flopset.json` and the item 10 report bit for bit | **PASS** (1.97e-6); pass (`v531`) |
| 3 | the generality report holds the 8 pots, and at the benchmark pot it gives the E of item 2 | pass (`v531`) |
| 4 | from the stored solves: P11 holds (identical numbers), and V11, A11, the MSEs and the values are those of the report | pass (`v531`) |
| 4 | the 23 flops in both flopset-5.30-v1 and flopset-5.31-v1, solved again, give the stored 5.30 numbers | pass (`v531`) |
| after 4 | the shared-error diagnostic of 5.30, computed again from the stored equities and the report | pass (`v531`) |
| 5 | decision D531 follows from the item 10 and item 11 reports by the rule of the plan | pass (`v531`; packaging) |
| values only | the chart libraries of 5.18, 5.19, 5.20 and 5.28 keep their bytes; no library, chart model or correction table of 5.31 | pass (`v531`; B0 (k); packaging; section "5.31") |
| B0 | every chart model of 5.30 trains to the same bytes (60 iterations); the page sources, flopset-5.30-v1 and `tools/pf530.js` are those of 5.30 | pass (`v531`) |
| kit 5.29 | shipped byte for byte | pass (B0 (l); packaging; section "5.31") |
| validation | `validate_windows531.ps1` keeps every section of 5.30 and adds "5.31"; the static checks of 5.20 (balance, syntax older PowerShell lacks, undefined names) | pass (`v520_win`) |
| validation | `validate_windows531.ps1` and the launcher are the files `make_script531.py` writes; the section "5.31" names the SHA-256 of the shipped set | pass (`v531`) |

## 4. Regression and self-tests of 5.31

* **The regression suite:** 956 tests, **953 passed, 0 failed, 3 skipped** (`validation/5.31/regression-5.31.tap.gz`).
  No test failed, so nothing was run again alone.
  * **Skipped**, each with its reason, the three of 5.30:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no OpenCL device here);
    * the Defender tool's check (no PowerShell here; it runs in `validate_windows531.ps1`).
  * **Included:** the 17 tests of `v531`, all passed. Among them are the spot check of the stored equities, P10 and the
    rebuild of the shipped set from them, item 4 recomputed from the stored solves, decision D531, and the comparison of
    every chart model with 5.30.
  * The suite ran with the 5.29 and the rebuilt 5.30 sources beside it (the B0 tests of `v530` and `v531`).

* **Self-tests:** all seventeen of the 5.31 `mwcli` exited 0 (`validation/5.31/selftests-5.31.txt`).
* **Reproducible build:** the tree was built twice more from two copies of the source. **9 of 9 artifacts identical**,
  and identical to the development build (`validation/5.31/reproducible-build-5.31.txt`).

## 5. Packaging

`validation/5.31/release531.py --wine` builds the archive, extracts it into an empty folder, and checks the Windows
programs from that copy under Wine 9.0:
* every manifest entry, with nothing unlisted;
* the build fingerprint;
* the self-tests and recorded states of 5.13 to 5.30;
* the 5.31 checks of BUILD-5.31.md (Packaging).

The record of that run, with the archive's SHA-256, is `EightMax-Windows-5.31.identity.json`. It is delivered beside
the archive, because a file cannot hold its own hash.

## Untested

* All of 5.30 and 5.31 on your PC.
* Everything listed under "untested" in CONVERGENCE-5.31.md.

No percentage of GTO is stated.
