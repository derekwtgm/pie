# EightMax 5.33: validation

Build `c120f595c7f7c533`. Development machine: an Ubuntu container with 4 logical processors and 16 GB.
* **Wine:** the Windows programs ran under Wine 9.0 on the same machine (packaging, section 5). The round-2 runner ran
  its quick trial under Wine with the official Windows Node.js 22.23.5 (section 3).
* **Hosted runner:** whether they also ran on a GitHub-hosted Windows runner is in `WINDOWS-CI-5.33.md`, delivered
  beside the archive.
* **Your PC:** 5.33 has not run there.
* **PowerShell:** not installed on this machine, and Wine's PowerShell stub runs nothing. So the round-2 launcher's
  PowerShell part (`run.ps1`), the lock and the busy check have not run anywhere yet unless the hosted run did.

## 1. Baseline: 5.32

Before any change, the delivered 5.32 archive was extracted into an empty folder and rebuilt with the toolchain of
BUILD-5.32.md. It gave build `a1b8c70b51535672` again. The four Windows programs and the offline page are
byte-identical to the delivered ones (`validation/5.33/baseline-5.32.txt`). Then, on that rebuilt 5.32:

* **Every self-test** of the 5.32 `mwcli`: all seventeen exited 0 (`validation/5.33/baseline-selftests-5.32.txt`).
* **The regression suite:** 975 tests, **972 passed, 0 failed, 3 skipped**
  (`validation/5.33/baseline-regression-5.32.tap.gz`). These are the totals of 5.32's own run. No test failed, so
  nothing was run again.
  * **Skipped**, each with its reason, the three of 5.32:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no device);
    * the Defender tool's check (no PowerShell).

## 2. Nothing that existed before behaves differently (B0), against 5.32

`validation/5.33/b0_533.sh` compares against the rebuilt 5.32 programs and sources (`validation/5.33/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.33 did not change is the 5.32 file. The native sources and every web source but `app.js` are among them | **1,157 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.32 web against 5.33 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.32 and 5.33 | **24 of 24 compared identical**. One configuration stops by design; the four 5.13 protocols are identical |
| (h) eqtime of 5.33: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models, 5.32 against 5.33, 400 iterations: 5.18, pf-5.19-v1, cash-5.20-v1 with and without the straddle, cash-5.27-sl-v1, cash-5.28-pt-v1 and pf-5.29-3w-v1; also pf-5.29-3w-v1 at first3 = 0 against the 5.18 model | **11 of 11 identical** (rule F5) |
| (j) the item 16 study of 5.27 | **4 of 4 state bodies identical** across 5.32 and 5.33. The spec written before 5.27 is still refused with its reason |
| (k) every chart library of 5.32 | **5 of 5 byte-identical** in 5.33; the only new one is `lib_deeplib531.js` (rule F5) |
| (l) the 5.29 three-way kit | **7 of 7 files byte-identical** in 5.33 |
| (m) flopset-5.30-v1, flopset-5.31-v1, flopset-5.32-v1 and `tools/pf530.js`, `pf531.js`, `pf532.js` | **6 of 6 byte-identical** in 5.33 |
| (n) the Stage A and three-way kits of 5.32, their runners and their launchers | **18 of 18 byte-identical** in 5.33 |

Every check exited 0. 5.33 refuses nothing new: no old file changes how it loads.

The two 5.32 launchers you are running and their kits (including pf-5.32-3r-v1) are shipped unchanged, byte for byte
(B0 (n); `v533`; packaging; section "5.33" of `validate_windows533.ps1`).

## 3. The changes

| Step | Test | Result |
|---|---|---|
| 1 | your Stage A zip is filed byte for byte (`release-5.32/pc-results/`, SHA-256 pinned) | pass (`v533`; packaging) |
| 1 | every F1 number and verdict recomputed from the raw `num` and `den` of every solve with the shipped tools: bit for bit the report in your zip | **PASS** (`v533`) |
| 1 | the same with an independent Python and numpy recomputation (`f6check.py`): largest relative difference 2.0e-14, every verdict the same | **PASS** (`v533`; `validation/5.33/stageA-check/`) |
| 1 | the F6(b) checks: manifest, class weights, 292 results a pot, nothing missing or extra, each result its job, 169 finite values a player, the count and the stop rule | **all PASS** |
| 2 | `plan-5.33.json` committed before any chart was solved; F1 to F6 and the stop rule equal those of `plan-5.32.json` word for word; no amendment | pass (`v533`; packaging) |
| 3 | the correction tables reproduce from the stored solves | pass (`v533`) |
| 3 | the charts C1, C2 and R1, solved again from zero: the states byte for byte | pass (`v533`, about 20 s each) |
| 3 | rules F2, F3 and F4, the round-2 estimate and the decision reproduce from the stored charts | pass (`v533`) |
| 3 | the library `lib_deeplib531.js` loads, and its exploitability is that of R1 | pass (`v533`) |
| 3 | the round-2 kit matches its manifest: 7 pots in order of R1's share, flopset-5.32-v1, 896 jobs; it rebuilds from your zip | pass (`v533`; packaging; section "5.33") |
| 3 | round-2 quick trial, Linux and Wine (Windows Node.js): exit 0, NOT COMPLETE (6 of 128 solves of pot 1); 6 of 6 solves identical number for number | pass (`validation/5.33/round2-quick/`) |
| 3 | one of those flops solved again in the suite gives the stored numbers | pass (`v533`) |
| 4 | the page: six-max 25 bb has the "Chart" row, 5.18 first, the 5.33 chart marked experimental, the pots and their shares stated; every other table and depth unchanged; no page errors | **10 of 10** (`tools/pf_ui533.js`, Playwright; `validation/5.33/ui533.json`) |
| 4 | the library says `first: false`, as the decision requires | pass (`v533`; packaging; section "5.33") |
| 5 | the changes reproduce from the stored charts | pass (`v533`) |
| 6 | the Stage B proposal reproduces from the stored charts E and your Stage A times | pass (`v533`) |
| lock | `run.ps1` of round 2 takes `tools/pclock533.ps1`, the lock file of the 5.32 launchers | static checks pass (`v533`; packaging). **Not run here** (no PowerShell); it runs in section "5.33" and on the hosted runner |
| busy | `tools/pcbusy533.ps1 -Check` refuses (exit 3, with the reason) while Stage A, the three-way test or round 2 runs; the validation launcher and round 2 call it first | static checks pass (`v533`; packaging). **Not run here**; section "5.33" and the hosted runner |
| validation | `validate_windows533.ps1` keeps every section of 5.32 and adds "5.33"; the static checks of 5.20 (balance, syntax older PowerShell lacks, undefined names) | pass (`v520_win`) |
| validation | `validate_windows533.ps1` and the launcher are the files `make_script533.py` writes | pass (`v533`) |

## 4. Regression and self-tests of 5.33

* **The regression suite:** 992 tests, **989 passed, 0 failed, 3 skipped** (`validation/5.33/regression-5.33.tap.gz`),
  on the delivered build `c120f595c7f7c533`. No test failed, so nothing was run again alone.
  * **Skipped**, each with its reason, the three of 5.32:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no OpenCL device here);
    * the Defender tool's check (no PowerShell here; it runs in `validate_windows533.ps1`).
  * **Included:** the 17 tests of `v533`, all passed. Among them:
    * F6: your Stage A numbers recomputed from the raw `num` and `den`, by the shipped tools and by `f6check.py`;
    * the charts C1, C2 and R1 solved again byte for byte;
    * F2 to F4 and the decision;
    * the page in a browser;
    * the round-2 kit rebuilt from your zip, and one round-2 flop solved again;
    * B0 against 5.32 (rule F5);
    * the 17th, added after the first hosted run: section "5.33" reads output files that may be empty as strings and starts
      no detail text with a number.
  * The suite ran with the 5.29, 5.30, 5.31 and rebuilt 5.32 sources beside it (the B0 tests of `v530` to `v533`), and
    with your Stage A zip (the F6 recomputation and the kit rebuild).
* **The first build failed on the hosted Windows runner, and it is kept.** The first build, `fe2d163df4f1eb4a`, passed
  everything on this machine: 991 tests, 988 passed, 0 failed, 3 skipped
  (`validation/5.33/regression-5.33-first-build.tap.gz`), plus the self-tests, B0, the trials and the packaging. Its
  hosted run (WINDOWS-CI-5.33.md, run 1) failed two checks of the new section "5.33" of `validate_windows533.ps1`.
  **Your `Run 5.11 to 5.33 validation.bat` would have exited 1 on them.** Both faults were mine, in that script:
  * **The busy check.** When nothing runs, the busy check prints nothing. The script read that empty output with
    `Get-Content -Raw`, which gives null in Windows PowerShell 5.1, and then called a method on it. The check never
    reached its verdict.
  * **The 5.32 kits check.** All 20 files were hashed, but the line that reports the result began with a number
    (`$want.Count + ' files…'`). PowerShell then tries to turn the text into a number, and fails.
  * **The fix** reads the output files as .NET strings, never null, and starts the detail text with a string. It is in
    `launchers/make_script533.py`, which writes the script; the script changed in three places. `v533` gained a test
    that finds both faults (it fails on the first build's script).
  * Tools and tests are part of the build fingerprint, so the tree was built again (`c120f595c7f7c533`). Everything was
    run again on it: the self-tests, B0, the round-2 trial under Wine, the browser test, the reproducible build, the
    whole suite and the packaging. The numbers in this document are from that build. No program source changed.
  * **The hosted workflow had a fault too.** It recorded the console output of a refused launcher where it should have
    recorded the exit code, so both of its refusal checks read FAIL. The refusals themselves are in the log: while round
    2 ran, the validation launcher said "REFUSED: The validation of 5.11 to 5.33 does not run while round 2 of 5.33
    runs" and exited 3. The workflow is corrected and was run again (WINDOWS-CI-5.33.md, run 2).

* **Self-tests:** all seventeen of the 5.33 `mwcli` exited 0 (`validation/5.33/selftests-5.33.txt`).
* **Reproducible build:** the tree was built twice more from two copies of the source. **9 of 9 artifacts identical**,
  and identical to the development build (`validation/5.33/reproducible-build-5.33.txt`).

## 5. Packaging

`validation/5.33/release533.py --wine` builds the archive, extracts it into an empty folder, and checks the Windows
programs from that copy under Wine 9.0:
* every manifest entry, with nothing unlisted;
* the build fingerprint;
* the self-tests and recorded states of 5.13 to 5.32;
* the 5.33 checks of BUILD-5.33.md (Packaging).

**A packaging run stopped at one check that is about this machine, not the release.** The check requires the Wine
user's study folder to start empty. The packaging script itself breaks that: a later step trains a small study in that
folder and does not remove it, so every packaging run leaves one checkpoint behind (one of each 5.33 build was found,
written during its packaging run; one of the 5.32 build `a1b8c70b51535672` was most likely left by 5.32's packaging).
Before each packaging run here, the checkpoint was moved aside and kept. The archive is not affected; on your PC the
packaging script does not run.

The record of that run, with the archive's SHA-256, is `EightMax-Windows-5.33.identity.json`. It is delivered beside
the archive, because a file cannot hold its own hash.

## Untested

* All of 5.30 to 5.33 on your PC, except the 5.32 validation and Stage A, which you ran.
* The lock, the busy check and `run.ps1` of round 2 anywhere but the hosted runner.
* Round 2 itself (896 solves): only its quick trial ran.
* Everything listed under "untested" in CONVERGENCE-5.33.md and FINAL-REPORT-5.33.md.

No percentage of GTO is stated.
