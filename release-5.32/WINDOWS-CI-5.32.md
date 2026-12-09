# EightMax 5.32 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.32-windows.yml`. It ran twice: **the first run failed, the second passed.** Both
used a GitHub-hosted virtual machine (Microsoft Windows Server 2025 Datacenter, 4 logical processors, 16 GiB, no GPU).
It is **not your PC.**

## Run 1: 48152132685, job 147781749417: **failure**

Log: `windows-ci/launcher-job-147781749417.log.gz`. The run took place on 2026-12-08 from 20:18 to 21:18 UTC, on the push
of commit `69cdf5a`. That commit held build `810857084c610c67`, archive `b4b52e37…6e3b0cd0`, which is no longer
delivered. The processor was an AMD EPYC 9V45.

| Step | Result |
|---|---|
| `Run 5.11 to 5.32 validation.bat` (41 minutes) | **529 passed, 1 failed, 2 skipped; exit status 1.** The failed check is the first of section "5.32": "the flop set flopset-5.32-v1 is shipped", with "strata as tagged False" for both sets. Everything else in the check held: 64 flops, weight 22,100, 15 strata at their raw weights, no reference flop, 128 distinct |
| Stage A `-Quick -Threads 2` | finished: 6 of 6 solves in 12.1 minutes (1.12 times the development machine's time); 6 of 6 identical number for number to the development machine's; zip written. **Its exit status was not recorded.** The workflow did not cache the process handle, so PowerShell's `ExitCode` stayed empty |
| the lock | **PASS**: the three-way launcher exited 3 ("REFUSED: the other 5.32 launcher is running") while Stage A ran, and created no work folder |
| three-way `-Quick -Threads 2` | exit 0; P532 PASS, P29 identical, NO VERDICT |
| thread limit | **PASS**: 14 processes, every one on 2 processors |
| `Run 5.23 measurement check.bat` | exit 0 |

**The cause.** The flop set was right; my check was wrong. It required each flop's stratum to be its texture plus its
own high-card group. The plan merges a group that gets no flop into its neighbour, and at 64 flops monotone K-high joins
monotone A-high as "monotone/AK". Two flops are in that stratum, AsKs4s (set 1) and AsKs5s (set 2). Your validation
launcher would have exited 1 the same way. The check now reads the merge from the flop set itself. The tree was built
again (`a1b8c70b51535672`) and every check was run again (VALIDATION-5.32.md). The workflow now caches the handle.

## Run 2: 48184866495, job 147897103580: **success**

Log: `windows-ci/launcher-job-147897103580.log.gz`. The run took place on 2026-12-08 23:15 to 2026-12-09 00:47 UTC, on
the push of commit `4ac9213`, at the first try. The processor was an AMD EPYC 7763.

The job used the **delivered archive**:
* its SHA-256, `c2d3deff1be18a9d384b9c417784aec8aab7807cc610141ac6342da98adbebc9`, equals the identity file's;
* it was extracted into an empty folder;
* the build is `a1b8c70b51535672`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.32 validation.bat` (63 minutes) | **530 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: all 8,005 files match. "Thread limit: 2 of 4 logical processors" |
| section "5.32", 7 checks | **7 of 7 passed**: the flop set (15 strata, merged stratum included); the Stage A kit and its set (flopset-5.32-v1, 7 pots); the three-way kit (8 pots, 32 flops, pf-5.32-3r-v1); the lock (held: exit 3; released: exit 0; both launchers take it); no chart from 5.32; flopset-5.30-v1, flopset-5.31-v1, `pf530.js`, `pf531.js` and the 5.29 kit unchanged; the files |
| `Run 5.32 Stage A on this PC.bat -Quick -Threads 2`, Node.js taken off the path | **exit status 0.** It downloaded Node.js 22.23.5 and checked its SHA-256. 6 of 6 solves in 19.7 minutes (1.81 times the development machine's time on this slower processor); **6 of 6 identical number for number** to the development machine's; NO VERDICT (a quick trial); zip written |
| the lock: `Run 5.32 three-way test on this PC.bat -Quick` while Stage A ran | **PASS**: exit 3, "REFUSED: the other 5.32 launcher is running", no work folder; Stage A kept running |
| `Run 5.32 three-way test on this PC.bat -Quick -Threads 2`, after Stage A | **exit status 0**; one flop at 200,000 deals; P532 PASS (22 pots, 11,154 shares, 0 different); P29 identical; H532 NO VERDICT (a quick trial); zip written |
| thread limit (a watcher recorded the affinity of every `node` and `mwcli` process) | **PASS**: 14 processes (8 node, 6 mwcli), every one with affinity `0x3` (2 processors) |
| `Run 5.23 measurement check.bat` with the 5.32 build | exit status 0; L1 self-check 12 of 12 identical: PASSED; QUICK TRIAL: no decision |

**What the two runs say about runtime.** The same 6 Stage A solves took 1.12 times the development machine's time on
one runner and 1.81 times on the other. A solve's time depends on the processor. That is why the Stage A estimate for
your PC (about 8.5 hours, between about 6 and 13) is an estimate. The launcher prints a measured one after its first 6
solves on your PC.

**A wording difference.** The three-way launcher's window says "about 16 to 21 hours"; the reports say "about 16
hours, between about 14 and 21". Both rest on your 5.29 run of 15.9 hours.

**Other workflows.** No other workflow ran for these commits. The commit that added this workflow carried `[skip ci]`
and started no run.

What this shows:
* the delivered 5.32 archive runs on a Windows machine;
* every check of `validate_windows532.ps1` passes there;
* both PC launchers run end to end in quick mode, inside the thread limit;
* each refuses to start while the other runs.

What it does not show: anything about your PC, its GPU, or the full Stage A and three-way runs. Nothing in this file is
evidence about your PC.
