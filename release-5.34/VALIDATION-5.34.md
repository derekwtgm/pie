# EightMax 5.34: validation

Build `93c7fae24fb09741`. Development machine: an Ubuntu container with 4 logical processors and about 15 GB.

* **Wine:** the Windows programs ran under Wine 9.0 on the same machine (packaging, section 5). The chart-check runner
  ran its quick trial under Wine with the official Windows Node.js 22.23.5 (section 3).
* **Hosted runner:** whether they also ran on a GitHub-hosted Windows runner is in `WINDOWS-CI-5.34.md`, delivered
  beside the archive.
* **Your PC:** 5.34 has not run there.
* **PowerShell:** not installed on this machine, and Wine's PowerShell stub runs nothing. So the chart check's PowerShell
  part (`run.ps1`), its lock and the busy check have not run anywhere yet, unless the hosted run did.

## 0. Two builds failed a regression test, and were replaced

The delivered build is the third: `93c7fae24fb09741`. Both earlier builds failed one test each, and both faults were
mine: 5.34 changed a file that an old test reads, and I did not change the old test with it. Neither earlier build was
packaged or delivered. The tests are in the build fingerprint, so each correction gave a new build identifier; no
program source changed between the three builds.

**First build, `c8109630c7a06393`.** It passed its self-tests (17 of 17), B0 (every check) and the reproducible build
(9 of 9). **Its regression suite failed at test 535**: "5.11 Windows validation" (`v511`) looked for
`validate_windows533.ps1 -Root` in the release tree's `windows.yml`, which 5.34 had changed to `validate_windows534.ps1`.
Eight more old tests (`v59`, `v513` to `v519`) look for the same old names in the same file, so they would have failed
too.

* The run was stopped after test 549; its record is `validation/5.34/regression-5.34-first-build-stopped.tap.gz`
  (549 tests reported: 547 passed, 1 skipped as in 5.33 for root permissions, 1 failed).
* The nine tests now name `validate_windows534.ps1` and `Windows-validation-5.34.json`. Before rebuilding, every test
  that reads a workflow was run alone: 17 tests, 15 passed, 0 failed, 2 skipped (they need the paths of the older
  releases, which only the full run sets).

**Second build, `36fef26dbc98d58b`.** It passed its self-tests (17 of 17), B0 (every check, the same numbers as in
section 2) and the reproducible build (9 of 9). **Its full regression suite failed one test: 1,004 tests, 1,000 passed,
1 failed, 3 skipped** (`validation/5.34/regression-5.34-second-build.tap.gz`). The failure was test 765, "5.25 item 3"
(`v525`). It checks the exact line of `tools/kit525/common.ps1` that lists the versions whose build the 5.25 kit accepts.
5.34 adds 5.34 to that line, as every release since 5.26 has, and 5.33 updated the test with it. I updated the line and
not the test.

* The test now expects the line with 5.34. Run alone, it passes.
* Before rebuilding I compared, file by file, the old tests 5.33 changed with those 5.34 changed. Each other kind of
  change 5.33 made is either made by 5.34 too (the version lists, the workflow's script names) or concerns 5.33's own
  new library and page, which 5.34 does not have.
* The skipped tests were the three of 5.33 (section 4). No other test failed.

**Third build, `93c7fae24fb09741`.** The self-tests, B0, the reproducible build and the whole regression suite (sections
2 and 4) were run again on it, and the packaging (section 5) ran only on it. The quick trials of section 3 ran before
any build, with the chart-check tools that all three builds share byte for byte; the rebuilds changed only the ten
tests.

## 1. Baseline: 5.33

Before any change, the delivered 5.33 archive and the archive delivered beside it were extracted into an empty folder.
They were rebuilt with the toolchain of BUILD-5.33.md and gave build `c120f595c7f7c533` again. The four Windows programs
and the offline page are byte-identical to the delivered ones (`validation/5.34/baseline-5.33.txt`). Then, on that
rebuilt 5.33:

* **Every self-test** of the 5.33 `mwcli`: all seventeen exited 0, with no check failed
  (`validation/5.34/baseline-selftests-5.33.txt`).
* **The regression suite:** 992 tests, **989 passed, 0 failed, 3 skipped**
  (`validation/5.34/baseline-regression-5.33.tap.gz`). These are the totals of 5.33's own run. No test failed, so
  nothing was run again.
  * **Skipped**, each with its reason, the three of 5.33:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no device);
    * the Defender tool's check (no PowerShell).

## 2. Nothing that existed before behaves differently (B0), against 5.33

`validation/5.34/b0_534.sh` compares against the rebuilt 5.33 programs and sources (`validation/5.34/b0/`):

| Check | Result |
|---|---|
| (a) `identity57.py`: 225 configurations, 1,782 training runs | **identical** (0 failures) |
| (a') `identity519.py`: every fixture | **224 of 224 identical** |
| (b) every source file that 5.34 did not change is the 5.33 file. The native sources and every web source are among them | **1,172 files identical, 0 unexpected differences** |
| (d) heads-up solver without rake: JavaScript, SIMD, scalar and native cores | **12 of 12 identical** in each of the four |
| (e) fixture generator `--check` | **26 of 26 identical** |
| (f) JavaScript engine, 5.33 web against 5.34 web | **119 of 119 spots identical** (200 iterations each) |
| (g) training continued across 5.33 and 5.34 | **24 of 24 compared identical**. One configuration stops by design; the four 5.13 protocols are identical |
| (h) eqtime of 5.34: the L1 self-check of 5.22 | **12 of 12 identical: PASSED** |
| (i) chart models, 5.33 against 5.34, 400 iterations: 5.18, pf-5.19-v1, cash-5.20-v1 with and without the straddle, cash-5.27-sl-v1, cash-5.28-pt-v1 and pf-5.29-3w-v1; also pf-5.29-3w-v1 at first3 = 0 against the 5.18 model | **11 of 11 identical** |
| (j) the item 16 study of 5.27 | **4 of 4 state bodies identical** across 5.33 and 5.34. The spec written before 5.27 is still refused with its reason |
| (k) every chart library of 5.33, pf-5.31-fs-v1 (`lib_deeplib531.js`) included | **6 of 6 byte-identical** in 5.34; no new library |
| (l) the 5.29 three-way kit | **7 of 7 files byte-identical** |
| (m) flopset-5.30-v1, flopset-5.31-v1, flopset-5.32-v1 and `tools/pf530.js`, `pf531.js`, `pf532.js` | **6 of 6 byte-identical** |
| (n) the Stage A and three-way kits of 5.32, their runners and their launchers | **18 of 18 byte-identical** |
| (o) the round-2 kit of 5.33, `pf533.js`, `pf533r.js`, `pc533r.js`, `pcbusy533.ps1`, `pclock533.ps1` and `Run 5.33 round 2 on this PC.bat` | **11 of 11 byte-identical** |
| (p) the page: every page source, and the built page with its three stamps (the build identifier, the version in `EM.BUILD` and the version in the title line) swapped back | **37 of 37 page sources identical; the built page is then the 5.33 page byte for byte** |

Every check exited 0. 5.34 refuses nothing new: no old file changes how it loads.

A slip of mine in (d): `b0_534.sh` was adapted from the 5.33 script and still wrote the solver records under 5.33's
names, `hu-*-532.json` for the 5.33 program and `hu-*-533.json` for the 5.34 program. That was found on the second
build's run. The script is corrected, and the run recorded here, on the third build, writes `hu-*-533.json` and
`hu-*-534.json`. The comparison is unchanged.

The round-2 launcher of 5.33 that your PC is running, and its kit, are shipped unchanged, byte for byte. This is
checked by B0 (o), `v534`, the packaging, and section "5.34" of `validate_windows534.ps1`.

## 3. The changes

| Part | Test | Result |
|---|---|---|
| plan | `plan-5.34.json` committed before any flop was drawn or solved (`f73ec6f`); no amendment; the fresh flops, power and chance committed next (`f85e538`), before any solve | pass (`v534`; packaging) |
| 1 | refset-5.34-v1 drawn again from the plan's seed: byte for byte; 164 distinct flops, none of the 5.26 reference or of flopset-5.32-v1; the excluded flops hold 20.4% of the weight | pass (`v534`; packaging; section "5.34") |
| 1 | the kit: the 7 records of part 1 are the round-2 kit's, unchanged, and `references()` on R1 makes them again exactly; UTG Raise 2, BB Call 1 added at R1; 1,440 jobs; `pf534.js kit` rebuilds it byte for byte | pass (`v534`) |
| 1 | G534 on synthetic data with every check of the plan: values near the truth PASS; one pot made bad FAILS on both conditions and is named; one small pot made bad FAILS on condition 2 alone; a missing, extra or foreign result or a null value gives NO VERDICT | pass (`v534`; `validation/5.34/check/synthetic/`) |
| 1 | the independent Python recomputation (`g534check.py`) on the three synthetic sets: every verdict the same; largest relative difference 1.9e-15, 6.5e-15 and 3.1e-15 | pass |
| 1 | the power statement (`power534.py`): its checks match your Stage A numbers and the item-11 numbers to 8.6e-14; 1,000 simulated references; 99.7% (standard error 0.2 points) | pass (`v534`) |
| 2 | "as in F1": on your Stage A data, `pf534.pairs` gives every number of `pf532a.f1` bit for bit (values, D1, D2, bounds, A11) | pass (`v534`) |
| 3 | the quick trial, Linux and Wine (Windows Node.js): exit 0, NOT COMPLETE (6 of 164 solves of pot 1); 6 of 6 solves identical number for number between the two, and to the development machine's timing solves of the same flops | pass (`validation/5.34/chart-check-quick/`) |
| 3 | one of those flops solved again in the suite gives the stored numbers | pass (`v534`) |
| 3 | the launcher: CRLF, `kit534c\run.ps1`, the busy check before the lock, the zip to send back, the ESTIMATE; the busy check knows the chart check; the lock file is that of the 5.32 and 5.33 launchers | static checks pass (`v534`; packaging). **Not run here** (no PowerShell); it runs in section "5.34" and on the hosted runner |
| validation | `validate_windows534.ps1` keeps every section of 5.33 and adds "5.34"; the static checks of 5.20 (balance, syntax older PowerShell lacks, undefined names) | pass (`v520_win`) |
| validation | `validate_windows534.ps1` and the launcher are the files `make_script534.py` writes; the launcher runs the busy check of 5.34 first | pass (`v534`) |

## 4. Regression and self-tests of 5.34

* **The regression suite:** 1,004 tests, **1,001 passed, 0 failed, 3 skipped** (`validation/5.34/regression-5.34.tap.gz`),
  on the delivered build `93c7fae24fb09741`. No test failed, so nothing was run again alone.
  * **Skipped**, each with its reason, the three of 5.33:
    * the read-only-folder test (this machine runs as root);
    * the OpenCL path (no OpenCL device here);
    * the Defender tool's check (no PowerShell here; it runs in `validate_windows534.ps1`).
  * **Included:** the 12 tests of `v534`, all passed. Among them:
    * the plan, written before measuring, with no amendment;
    * refset-5.34-v1 drawn again byte for byte, and its distance from the 5.26 reference and flopset-5.32-v1;
    * the kit rebuilt byte for byte;
    * G534 and the retest on the three synthetic sets, with the Python recomputation, and NO VERDICT on bad input;
    * "as in F1" on your Stage A data, bit for bit;
    * the power statement;
    * one quick-trial flop solved again;
    * the launcher, the busy check, the lock and the validation script (static checks);
    * B0 against 5.33.
  * The suite ran with the 5.29 to 5.32 sources and the rebuilt 5.33 sources beside it (the B0 tests of `v530` to
    `v534`), and with your Stage A zip.
* **The first two builds failed one test each** (tests 535 and 765). Section 0 says why and what was done.
* **Self-tests:** all seventeen of the 5.34 `mwcli` exited 0, with no check failed (`validation/5.34/selftests-5.34.txt`).
* **Reproducible build:** the tree was built twice more from two copies of the source. **9 of 9 artifacts identical**,
  and identical to the development build (`validation/5.34/reproducible-build-5.34.txt`).

## 5. Packaging

`validation/5.34/release534.py --wine` builds the archive, extracts it into an empty folder, and checks the Windows
programs from that copy under Wine 9.0. It checks:

* every manifest entry, with nothing unlisted;
* the build fingerprint;
* the self-tests and recorded states of 5.13 to 5.33;
* the 5.34 checks of BUILD-5.34.md (Packaging).

As in 5.33, each packaging run leaves one study checkpoint in the Wine user's study folder, and the next run's check
requires that folder to start empty. Before the packaging run here, the leftover checkpoint was moved aside and kept.
The archive is not affected.

The record of that run, with the archive's SHA-256, is `EightMax-Windows-5.34.identity.json`. It is delivered beside the
archive, because a file cannot hold its own hash.

## Untested

* All of 5.34 on your PC.
* The lock, the busy check and `run.ps1` of the chart check anywhere but the hosted runner.
* The chart check itself (1,440 solves): only its quick trial ran.
* G534 and the retest: no verdict exists.

No percentage of GTO is stated.
