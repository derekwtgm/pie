# EightMax 5.32: validation

Build `a1b8c70b51535672`. Development machine: an Ubuntu container with 4 logical processors and 16 GB.
* **Wine:** the Windows programs ran under Wine 9.0 on the same machine (packaging, section 5). Both PC runners ran
  their quick trials under Wine with the official Windows Node.js 22.23.5 (section 3).
* **Hosted runner:** whether they also ran on a GitHub-hosted Windows runner is in `WINDOWS-CI-5.32.md`, delivered
  beside the archive.
* **Your PC:** they have not run there.
* **PowerShell:** not installed on this machine, and Wine's PowerShell stub runs nothing. So the launchers' PowerShell
  part (`run.ps1`) and the lock have not run anywhere yet unless the hosted run did.

## 1. Baseline: 5.31

Before any change, the delivered 5.31 archive was extracted into an empty folder and rebuilt with the toolchain of
BUILD-5.30.md. It gave build `bdf1064554ad8e33` again. The four Windows programs and the offline page are
byte-identical to the delivered ones (`validation/5.32/baseline-5.31.txt`). Then, on that rebuilt 5.31:

* **Every self-test** of the 5.31 `mwcli`: all seventeen exited 0 (`validation/5.32/baseline-selftests-5.31.txt`).
* **The regression suite:** 956 tests, **953 passed, 0 failed, 3 skipped**
  (`validation/5.32/baseline-regression-5.31.tap.gz`). The totals are those of 5.31's own run. No test failed, so
  nothing was run again.
  * **Skipped**, each with its reason, the three of 5.31:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no device);
    * the Defender tool's check (no PowerShell).

## 2. Nothing that existed before behaves differently (B0), against 5.31

`validation/5.32/b0_532.sh` compares against the rebuilt 5.31 programs and sources (`validation/5.32/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.32 did not change is the 5.31 file. The web and native sources are all among them | **1,140 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.31 web against 5.32 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.31 and 5.32 | **24 of 24 compared identical**. One configuration stops by design; the four 5.13 protocols are identical |
| (h) eqtime of 5.32: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models, 5.31 against 5.32, 400 iterations: 5.18, pf-5.19-v1, cash-5.20-v1 with and without the straddle, cash-5.27-sl-v1, cash-5.28-pt-v1 and pf-5.29-3w-v1; also pf-5.29-3w-v1 at first3 = 0 against the 5.18 model | **11 of 11 identical** |
| (j) the item 16 study of 5.27 | **4 of 4 state bodies identical** across 5.31 and 5.32. The spec written before 5.27 is still refused with its reason |
| (k) every chart library of 5.31 | **5 of 5 byte-identical** in 5.32 |
| (l) the 5.29 three-way kit | **7 of 7 files byte-identical** in 5.32 |
| (m) flopset-5.30-v1, flopset-5.31-v1, `tools/pf530.js` and `tools/pf531.js` | **4 of 4 byte-identical** in 5.32 |

Every check exited 0. 5.32 refuses nothing new: no old file changes how it loads.

## 3. The changes

| Part | Test | Result |
|---|---|---|
| plan | the plan is in the release folder, committed before anything was measured or fitted, with no amendment | pass (`v532`; packaging) |
| inputs | the stored exact equities of 5.30: 20 flop classes (seed 5320002) recomputed, every number bit for bit, for the benchmark and the generality ranges | **PASS**, 0 numbers different (`v532`; `item10/spotcheck-*.json`) |
| 1 | the strata: texture by high-card group (A, K, QJ, T9); each keeps its raw weight exactly; a group with no flop merged with its lighter neighbour by the plan's rule | pass (`v532`) |
| 1 | `kit532/flopset.json`: two disjoint sets of 64 flops of the two pools, each stratum at its allocation and its raw weight (22,100 in all), none of the 164 reference flops; its SHA-256 pinned | pass (`v532`; packaging; `validate_windows532.ps1` section "5.32") |
| 1 | P10 from the stored equities, and `tools/pf532.js sets` run again gives `kit532/flopset.json` and the item 10 report bit for bit | **PASS** (1.97e-6); pass (`v532`) |
| 1 | the generality report holds the 8 pots, and at the benchmark pot it gives the E of item 10 | pass (`v532`) |
| 1 | from the stored solves: P11 holds (identical numbers), and V11, A11, the MSEs and the values are those of the report | pass (`v532`) |
| 1 | the 18 flops in both flopset-5.31-v1 and flopset-5.32-v1, solved again, give the stored 5.31 numbers | pass (`same531.json`) |
| 1 | decision D532 follows from the item 10, generality and item 11 reports by the rule of the plan | pass (`v532`; packaging) |
| 2 | the Stage A kit matches its manifest; its sets are those of the set D532 kept; 7 pots, most frequent first; 292 solves a pot | pass (`v532`; packaging; section "5.32") |
| 2 | quick trial, Linux and Wine (thread limit 2): 6 of 6 solves identical number for number to the development machine's; a zip of 10 files with forward slashes; NO VERDICT. Run on the first build's tree; the kit and every tool it runs are byte-identical in the delivered tree (since then only eight test files and `validate_windows532.ps1` changed) | pass (`validation/5.32/stageA/quick-*.log`) |
| 2 | resume: a second run finds "6 finished already" and solves nothing again; Ctrl+C writes the zip and leaves no solver running | pass (`validation/5.32/stageA/resume-linux.log`, `interrupt-linux.log`) |
| 3 | P532: pf-5.32-3r-v1 at 0 is the 5.18 estimate at 170 three-way pots of the four charts (86,190 shares, 0 different) | **PASS** (`threeway/zero.json`; the quick check in `v532` and in the kit) |
| 3 | the fit recomputes from your 5.29 zip (a byte copy) to `kit532t/fit.json`; shape b is chosen by the rule (68.73 < 72.61) | pass (`v532`) |
| 3 | the 8 test pots follow the rule written first (one a chart and role, most frequent, none of the eight); the 32 flops (seed 5320001) are new | pass (`v532`) |
| 3 | quick trial with the 5.32 mwcli, Linux and Wine: exit 0, P532 PASS, P29 identical, H532 NO VERDICT; Linux and Wine identical number for number | pass (`validation/5.32/threeway/trials/`) |
| lock | both `run.ps1` take `tools/pclock532.ps1`; the second launcher is refused with exit 3 while the first runs | static checks pass (`v532`; packaging). **Not run here** (no PowerShell); it runs in section "5.32" and on the hosted runner |
| values only | the chart libraries keep their bytes; no library, chart model or correction table of 5.32 reaches the page | pass (`v532`; B0 (k); packaging; section "5.32") |
| validation | `validate_windows532.ps1` keeps every section of 5.31 and adds "5.32"; the static checks of 5.20 (balance, syntax older PowerShell lacks, undefined names) | pass (`v520_win`) |
| validation | `validate_windows532.ps1` and the launcher are the files `make_script532.py` writes | pass (`v532`) |

## 4. Regression and self-tests of 5.32

* **The regression suite:** 975 tests, **972 passed, 0 failed, 3 skipped** (`validation/5.32/regression-5.32.tap.gz`),
  on the delivered build `a1b8c70b51535672`. No test failed, so nothing was run again alone.
  * **Skipped**, each with its reason, the three of 5.31:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no OpenCL device here);
    * the Defender tool's check (no PowerShell here; it runs in `validate_windows532.ps1`).
  * **Included:** the 19 tests of `v532`, all passed. Among them:
    * the spot check of the stored equities;
    * P10 and the rebuild of the shipped set from them;
    * item 11 recomputed from the stored solves;
    * decision D532;
    * the three-way fit recomputed from your 5.29 zip;
    * P532;
    * the comparison of every chart model with 5.31.
  * The suite ran with the 5.29, 5.30 and rebuilt 5.31 sources beside it (the B0 tests of `v530`, `v531` and `v532`).
* **A first run failed, and it is kept** (`validation/5.32/regression-5.32-first-run.tap.gz`, on a first build
  `0860c49cce0b12b2` that was not delivered): 975 tests, 970 passed, **2 failed**, 3 skipped.
  * The two failures, `v511` and `v513`, were mine. Eight older tests (`v511`, `v513` to `v519`) check that the
    release tree's workflow names the current validation script. I had added 5.32 to their version lists but left the
    script name at `validate_windows531.ps1`. 5.31 had changed both lines.
  * I corrected the eight files while that run was still going, so `v514` to `v519` ran corrected in it and passed.
    As first built, they carry the same assertion, so they would have failed too; that was not run.
  * The fix changed only those eight test files (one line each). Tests are part of the build fingerprint, so the tree
    was built again. The self-tests, B0, the three-way quick trials, the reproducible build and the whole suite were
    then run again on the new build.
  * No program changed: both builds come from the same native and web sources.
* **The hosted Windows runner then found a fault this machine cannot find** (no PowerShell here). It ran the second
  build, `810857084c610c67`, pushed in commit `69cdf5a`. One check of the new section "5.32" of
  `validate_windows532.ps1` failed: "the flop set flopset-5.32-v1 is shipped", with "strata as tagged False".
  * **The flop set was right; the check was wrong.** It required each flop's stratum to be its texture and its own
    high-card group. The plan merges a group that gets no flop into its neighbour: at 64 flops, monotone K-high joins
    monotone A-high as "monotone/AK". Two flops (AsKs4s and AsKs5s) are in that stratum.
  * The check now reads the merge from the flop set itself (`strata[].groups[].groups`) and the high-card group from
    each flop's tags.
  * Tried here on the same logic in JavaScript: it accepts the shipped set, and it rejects a set with one flop moved to
    another stratum, one flop's group changed, or the merged stratum renamed. The PowerShell itself runs only on the
    hosted runner (WINDOWS-CI-5.32.md).
  * The fix is in `launchers/make_script532.py`, which writes the script. Tools are part of the build fingerprint, so
    the tree was built a third time (`a1b8c70b51535672`). The self-tests, B0, the three-way quick trials, the
    reproducible build, the whole suite and the packaging were run again on it. The numbers in this document are from
    that build.

* **Self-tests:** all seventeen of the 5.32 `mwcli` exited 0 (`validation/5.32/selftests-5.32.txt`).
* **Reproducible build:** the tree was built twice more from two copies of the source. **9 of 9 artifacts identical**,
  and identical to the development build (`validation/5.32/reproducible-build-5.32.txt`).

## 5. Packaging

`validation/5.32/release532.py --wine` builds the archive, extracts it into an empty folder, and checks the Windows
programs from that copy under Wine 9.0:
* every manifest entry, with nothing unlisted;
* the build fingerprint;
* the self-tests and recorded states of 5.13 to 5.31;
* the 5.32 checks of BUILD-5.32.md (Packaging).

The record of that run, with the archive's SHA-256, is `EightMax-Windows-5.32.identity.json`. It is delivered beside
the archive, because a file cannot hold its own hash.

## Untested

* All of 5.30, 5.31 and 5.32 on your PC.
* The lock and both `run.ps1` anywhere but the hosted runner.
* Everything listed under "untested" in CONVERGENCE-5.32.md.

No percentage of GTO is stated.
