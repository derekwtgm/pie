# EightMax 5.35: validation

Build `2e68f567199245a4`. Development machine: an Ubuntu container with 4 logical processors and about 15 GB.

* **Wine:** the Windows programs ran under Wine 9.0 on the same machine (packaging, section 5).
* **Hosted runner:** whether they also ran on a GitHub-hosted Windows runner is in `WINDOWS-CI-5.35.md`, delivered
  beside the archive.
* **Your PC:** 5.35 has not run there.
* **PowerShell:** not installed on this machine, so `validate_windows535.ps1` and the busy check run only on the hosted
  runner and on your PC.

## 0. The first build failed a regression test, and was replaced

The delivered build is the second: `2e68f567199245a4`. The first build, `987e913c12f89170`, failed one regression test.
The fault was mine, and it is the same slip I made in 5.34: 5.35 changed a file that old tests read, and I did not
change those tests with it. The first build was not packaged or delivered. The tests are in the build fingerprint, so
the correction gave a new build identifier. No program source changed between the two builds.

**First build, `987e913c12f89170`.**

* **Passed:** its self-tests (17 of 17) and the browser check of the page (17 of 17).
* **Its regression suite failed at test 535:** "5.11 Windows validation" (`v511`) looked for `validate_windows534.ps1
  -Root` in the release tree's `windows.yml`, which 5.35 changed to `validate_windows535.ps1`.
* **The run was stopped after test 535,** together with B0, which had then passed (a), (a'), (b) and (d) for two of the
  four cores. Its record is `validation/5.35/regression-5.35-first-build-stopped.tap.gz`: 535 tests reported, 533
  passed, 1 skipped (root permissions, as in 5.34), 1 failed.
* **The correction:**
  * I compared, line by line, every old test that 5.34 changed with the same test in 5.35. Eight tests (`v59`, `v511`,
    `v513` to `v518`) still named the 5.34 script and result file in the workflow check, a line 5.34 had updated.
  * They now name `validate_windows535.ps1` and `Windows-validation-5.35.json`.
  * Every one of the 19 old tests 5.34 changed now has its 5.35 change at the same lines.
* **Checked before rebuilding:**
  * The page-reading old tests that the stopped run had not reached (`v520_chart`, `v521`, `v526`, `v528`) were run on
    the corrected tree: 39 of 39 passed. 5.35 is the first release since 5.33 to change the page.

**Second build, `2e68f567199245a4`.** Everything was run again on it:

* the self-tests;
* the browser check (the same record, byte for byte);
* B0;
* the reproducible build;
* the regression suite.

The packaging (section 5) ran only on it. Two more things went wrong on this build, both in my scripts, not in 5.35:

* **B0 (p) failed twice, both times because of my script.** (p) builds the page without the new library and checks it
  against the 5.34 page.
  * **First run:** the script copied `source/` alone, and the build fingerprint reads `.github/workflows`, so no page was
    built. I met this in the dry run before the plan and fixed it there, but not in the script.
  * **Second run:** the page was built and passed the 5.33 browser check, 10 of 10, as the 5.34 page does. The script
    then made sure the library was absent by searching for any mention of `EM.DEEP_LIB535`. `app.js` mentions it in
    every build (`EM.DEEP_LIB535 || null`).
  * **The fix:** the script now copies `.github` too and searches for the library's own assignment
    (`EM.DEEP_LIB535 = {`): once in the 5.35 page, never in the page built without it. The script is not in the
    fingerprint.
  * **Third run:** B0 was run a third time in full (section 2).
  * **Records:** the earlier runs' summaries are `validation/5.35/b0-first-run-summary.txt` and
    `b0-second-run-summary.txt`. Every other check exited 0 in all three runs, with the same results.
* **The first regression run on this build was cut off at test 963,** at the 2-hour limit of the background task that
  ran the build and the suite together. Its record is
  `validation/5.35/regression-5.35-second-build-stopped-at-time-limit.tap.gz`: 963 tests reported, 959 passed, 3
  skipped (the three of 5.34), 1 failed (test 520, section 4). The suite was then run again in full, detached from that
  limit.

## 1. Baseline: 5.34

Before any change, the delivered 5.34 archive and the archive delivered beside it were extracted into an empty folder.
They were rebuilt with the toolchain of BUILD-5.34.md and gave build `93c7fae24fb09741` again. The four Windows programs
and the offline page are byte-identical to the delivered ones (`validation/5.35/baseline-5.34.txt`). Then, on that
rebuilt 5.34:

* **Every self-test** of the 5.34 `mwcli`: all seventeen exited 0, with no check failed
  (`validation/5.35/baseline-selftests-5.34.txt`).
* **The regression suite:** 1,004 tests, **1,001 passed, 0 failed, 3 skipped**
  (`validation/5.35/baseline-regression-5.34.tap.gz`). These are the totals of 5.34's own run. No test failed, so
  nothing was run again.
  * **Skipped**, each with its reason, the three of 5.34:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no device);
    * the Defender tool's check (no PowerShell).

The plan, `plan-5.35.json`, was committed after this (`85dbac2`), before the R2 table was written and before R2 was
solved.

## 2. Nothing that existed before behaves differently (B0, rule F5), against 5.34

`validation/5.35/b0_535.sh` compares against the rebuilt 5.34 programs and sources (`validation/5.35/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.35 did not change is the 5.34 file. The native sources and every web source but `app.js` are among them | **1,182 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.34 web against 5.35 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.34 and 5.35 | **24 of 24 compared identical**. One configuration stops by design; the four 5.13 protocols are identical |
| (h) eqtime of 5.35: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models, 5.34 against 5.35, 400 iterations: 5.18, pf-5.19-v1, cash-5.20-v1 with and without the straddle, cash-5.27-sl-v1, cash-5.28-pt-v1 and pf-5.29-3w-v1; also pf-5.29-3w-v1 at first3 = 0 against the 5.18 model | **11 of 11 identical** |
| (j) the item 16 study of 5.27 | **4 of 4 state bodies identical** across 5.34 and 5.35. The spec written before 5.27 is still refused with its reason |
| (k) every chart library of 5.34, pf-5.31-fs-v1 round 1 (`lib_deeplib531.js`) included | **6 of 6 byte-identical**; the only new library is `lib_deeplib535.js` |
| (l) the 5.29 three-way kit | **7 of 7 files byte-identical** |
| (m) flopset-5.30-v1, flopset-5.31-v1, flopset-5.32-v1 and `tools/pf530.js`, `pf531.js`, `pf532.js` | **6 of 6 byte-identical** |
| (n) the Stage A and three-way kits of 5.32, their runners and their launchers | **18 of 18 byte-identical** |
| (o) the round-2 kit of 5.33, `pf533.js`, `pf533r.js`, `pc533r.js`, `pcbusy533.ps1`, `pclock533.ps1` and its launcher | **11 of 11 byte-identical** |
| (p) the page: every page source but `app.js` identical, the only new one `lib_deeplib535.js`; the 5.35 page built without that library has no library of round 2, and passes the 5.33 browser check (`pf_ui533.js` of 5.34, unchanged), as the 5.34 page does | **sources as stated; 10 of 10 on both pages** |
| (q) the chart-check kit of 5.34, `pf534.js`, `pc534c.js`, `pcbusy534.ps1`, `pclock534.ps1`, `pf_ui533.js` and its launcher | **13 of 13 byte-identical** |

Every check exited 0 (third run; section 0 says why B0 ran three times). 5.35 refuses nothing new: no old file changes
how it loads. What 5.35 adds to `app.js` is reached only through the round-2 library: without it, the page behaves as
the 5.34 page in the 5.33 browser check.

## 3. The changes

| Part | Test | Result |
|---|---|---|
| plan | `plan-5.35.json` committed after the baseline and before any number of R2 (`85dbac2`); no amendment | pass (`v535`; packaging) |
| step 1 | P1: the filed round-2 zip (SHA-256); `tools/pf533r.js report`, unchanged, writes its `round2-values.json`, `round2-report.json` and `summary.txt` again byte for byte | pass (`pre.json`; `v535` again from the zip) |
| step 1 | P2: Python (`p2check.py`) recomputes the corrections from the raw `num` and `den`: 2,366 class values, 0 differ; u to 1e-12 (largest relative difference 0); 0 classes near a rounding boundary | pass (`p2.json`; `v535` again) |
| step 1 | P3: the 7 pots are those F4 called in 5.33 and the corrected pots of R1; each kit record equals `references()` on R1 | pass (`pre.json`; `v535` again) |
| step 1 | P4: `tools/pf533.js rules`, unchanged, writes the 5.33 `rules.json` byte for byte | pass (`pre.json`; `v535` again) |
| step 2 | `tables-R2.json` written again byte for byte | pass (`v535`) |
| step 2 | R2 solved twice: state byte for byte, `chart-R2.json` byte for byte apart from its seconds; solved a third time in the suite: the same state (SHA-256 `0a99a5f4…`) and json | pass (`same.json`; `v535`) |
| step 2 | F2, F3, F4 (`pf533.js rules`, unchanged) written again byte for byte; the distances in Python (`dcheck.py`) agree exactly; F4 FAILS (9.615 against 3.196), F3 PASSES (0.00050) | pass (`rules.json`, `dcheck.json`; `v535`) |
| step 3 | the decision written again byte for byte: not shown first, rule F4 | pass (`decision.json`; `v535`) |
| step 4 | `lib_deeplib535.js` written again byte for byte; it loads into the pf-5.19-v1 tree with the recorded exploitability; its chart is `chart-R2.json`'s; `lib_deeplib531.js` keeps its bytes | pass (`v535`; packaging) |
| step 4 | the page in Chromium (`pf_ui535.js`): three charts for six-max 25 bb, 5.18 first, R2 decoded from the page equals `chart-R2.json`'s pack, the notes of all three charts, remembered choices kept, other depths and eight-max unchanged, no page errors | **17 of 17** (`ui535.json`; `v535` again on the built page) |
| step 5 | `pf533.js changes` (R2 beside 5.18) and `pf535.js vsr1` (R2 beside R1) written again byte for byte | pass (`v535`) |
| validation | `validate_windows535.ps1` and the launcher are the files `make_script535.py` writes; the launcher runs the busy check of 5.34 first; the 40 kept files keep their bytes | pass (`v535`; packaging) |
| validation | `validate_windows535.ps1` keeps every section of 5.34 and adds "5.35"; the static checks of 5.20 | pass (`v520_win`) |

## 4. Regression and self-tests of 5.35

* **The regression suite:** 1,016 tests, **1,013 passed, 0 failed, 3 skipped** (`validation/5.35/regression-5.35.tap.gz`),
  on the delivered build `2e68f567199245a4`. It ran detached from any time limit; the third run of B0 ran beside its first part. No
  test failed, so nothing was run again alone.
  * **Skipped**, each with its reason, the three of 5.34:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no OpenCL device here);
    * the Defender tool's check (no PowerShell here; it runs in `validate_windows535.ps1`).
  * **Included:** the 12 tests of `v535`, all passed. They redo here, from the inputs:
    * the plan, written before measuring, with no amendment;
    * the preconditions, P1 and P2 again from your round-2 zip;
    * the table of R2, byte for byte;
    * R2 solved a third time: the recorded state and json;
    * the rules and the decision, byte for byte, with the Python distances;
    * the library, byte for byte;
    * the page sources and the page in Chromium;
    * R2 beside 5.18 and beside R1;
    * the validation script and launcher, and the kept files;
    * B0 against 5.34.
  * The suite ran with the 5.29 to 5.33 sources and the rebuilt 5.34 sources beside it (the B0 tests of `v530` to
    `v535`), with your Stage A zip and with your round-2 zip.
* **Test 520 on the cut-off run.** In the run that was cut off at its time limit (section 0), test 520, "5.10 processing
  modes" (`v510`), failed while B0 ran beside the suite. It failed the same way as in the 5.29 baseline, 5.29 and 5.30:
  a scheduling decision from a timed throughput measurement ("CUDA" against "CPU after measuring CUDA"). In the full
  run above it passed. 5.35 changes nothing that this test exercises (B0 (b)).
* **The first build failed one test** (test 535). Section 0 says why and what was done.
* **Self-tests:** all seventeen of the 5.35 `mwcli` exited 0, with no check failed (`validation/5.35/selftests-5.35.txt`).
* **Reproducible build:** the tree was built twice more from two copies of the source. **9 of 9 artifacts identical**,
  and identical to the development build (`validation/5.35/reproducible-build-5.35.txt`).

## 5. Packaging

`validation/5.35/release535.py --wine` builds the archive, extracts it into an empty folder, and checks the Windows
programs from that copy under Wine 9.0. It checks:

* every manifest entry, with nothing unlisted;
* the build fingerprint;
* the self-tests and recorded states of 5.13 to 5.34;
* the 5.35 checks of BUILD-5.35.md (Packaging).

**The first packaging run failed, in my own new check.** It stopped at the 5.35 part of step 3. `decision.json` holds
F3 and F4 as plain booleans, and the check read them as records (`dec35['F4']['pass']`). Every check before that point
had passed.

* The check now compares the booleans and asserts that they are booleans.
* The packaging script is in the archive, so the archive was made again.
* The second run is the one recorded here.

As in 5.34, each packaging run leaves one study checkpoint in the Wine user's study folder, and the next run's check
requires that folder to start empty. Before the second run, the checkpoint the first run left was moved aside and kept.
The archive is not affected.

Two files are delivered beside the archive, in `EightMax-5.35-evidence-beside.zip`, so that the archive stays under the
repository's 100 MiB limit: `validation/5.34/linux-bin/mwcli` and `validation/5.35/chart/chart-R2.state`.

The record of that run, with the archive's SHA-256, is `EightMax-Windows-5.35.identity.json`. It is delivered beside the
archive, because a file cannot hold its own hash.

## Untested

* All of 5.35 on your PC.
* `validate_windows535.ps1` and the busy check anywhere but the hosted runner.

No percentage of GTO is stated.
