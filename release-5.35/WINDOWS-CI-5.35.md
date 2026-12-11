# EightMax 5.35 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.35-windows.yml`. It ran once, on the push of the delivery commit `c70092b`,
and **passed**. It used a GitHub-hosted virtual machine:
* Microsoft Windows Server 2025 Datacenter 10.0.26100;
* AMD EPYC 9V45 96-Core Processor, 4 logical processors;
* 16 GiB of memory and no GPU;
* Windows PowerShell 5.1.26100.

It is **not your PC.** This runner has a different processor from the 5.34 runner (an Intel Xeon Platinum 8370C).

## Run 48872219219, job 150291456969: **success**

The log is `windows-ci/launcher-job-150291456969.log.gz`, as GitHub served it. The run lasted from 2026-12-11 20:45
to 21:44 UTC.

The job used the **delivered archive**:
* its SHA-256, `62a8789ae4afeecdd7bb9dd3f065a0494c75be374d51c2fa5f207d7d9bc75a21`, equals the identity file's;
* it was extracted into an empty folder;
* `mwcli.exe --build-id` gives `EightMaxBuild=2e68f567199245a4`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.35 validation.bat` (42 minutes, 20:47 to 21:30), with no other EightMax launcher running | **549 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** The 14 self-tests of `mwcli.exe` (5.7 to 5.20) each say "every check passed". Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: all 8,294 files match. `EightMax-5.35-results.zip` written |
| section "5.35", 6 checks | **6 of 6 passed**: the library of pf-5.31-fs-v1-r2 is the one this release measured (SHA-256 `e72c048c…`, six-max 25 bb, 8 pots, 7 from flop solves, **not shown first**, because rule F4 failed); its chart is `chart-R2.json` (SHA-256 `dfc1421c…`), the two solves of R2 were the same, and the state is delivered beside the archive; d(R2, R1) 9.6148 against d(C1, C2) 3.1962, as recorded; the page offers the three six-max 25 bb charts (5.18, round 1, round 2) and the browser check of the release passed (17 of 17); every other chart library keeps its bytes, and so do the 5.34 chart-check kit and the 5.33 round-2 kit with their launchers (40 files); the validation launcher runs the 5.34 busy check before anything else; the release folder carries plan-5.35.json, CONVERGENCE-5.35.md, WINDOWS-CI-5.34.md and the R2 records |
| sections "5.11" to "5.34" | every check passed, apart from the two GPU sections skipped above. The lock and busy checks of 5.32, 5.33 and 5.34 passed again |
| `Run 5.34 chart check on this PC.bat -Quick -Threads 2`, Node.js taken off the path | **exit status 0.** 6 of the 164 solves of pot 1 (BTN Raise 2, BB Call 1), 2 at a time, took **5.4 minutes**: 60 to 80 iterations, 0.372% to 0.500% of the pot. The launcher reports "Solves also made on the development machine: 6, identical number for number: 6". NOT COMPLETE (a quick trial). Zip written (9 files) |
| while the chart check ran: `Run 5.11 to 5.35 validation.bat` | **refused, exit 3**: "REFUSED: The validation of 5.11 to 5.35 does not run while the chart check of 5.34 runs (process 8764, 1632)." Nothing was run |
| while the chart check ran: `Run 5.33 round 2 on this PC.bat -Quick` (same folder) | **refused, exit 3** by the shared lock: "REFUSED: another EightMax PC launcher of this folder is running (the chart check of 5.34 …, process 8764)." Its work folder and zip were not touched, and the chart check kept running |
| `Run 5.33 round 2 on this PC.bat -Quick -Threads 2`, after the chart check | **exit status 0**: 6 of 128 solves of pot 1 in 4.2 minutes; NOT COMPLETE (a quick trial); zip written (10 files) |
| while round 2 ran: `Run 5.34 chart check on this PC.bat -Quick` | **refused, exit 3**: "REFUSED: The chart check of 5.34 does not run while round 2 of 5.33 runs (process 3272, 4468)." Its finished quick folder and zip were not changed, and round 2 kept running |
| while round 2 ran: `Run 5.11 to 5.35 validation.bat` | **refused, exit 3**, naming round 2 of 5.33 |
| thread limit (a watcher recorded the affinity of every `node` and `mwcli` process) | **PASS**: 14 `node` processes, every one with affinity `0x3` (2 processors) |
| `Run 5.23 measurement check.bat` with the 5.35 build | exit status 0; L1 self-check 12 of 12 identical: PASSED; QUICK TRIAL: no decision |
| Result | success: every launcher returned 0, both busy checks refused, the zips were written and the thread-limit check passed |

**Times on this runner.** The same quick trials, with the same kits:

| Quick trial | 5.34 runner (Intel Xeon) | This runner (AMD EPYC) |
|---|---:|---:|
| Chart check | 10.1 min | 5.4 min |
| Round 2 | 8.0 min | 4.2 min |

Only the hosted machine changed, so the difference in time says nothing about the build. These times say nothing
about your PC either.

**Node.js.** Node.js was taken off the path before the chart check. The launchers then ran Node.js 22.23.5 from the
folder the kits share (`source\tools\kit529\node`); the refused round-2 launcher says "downloaded earlier". The run's
uploaded reports were not fetched from here: the network of this environment does not allow the host that serves
them. They stay on the run's page on GitHub for the retention period.

**The known fault in the quick trial's last line is still there.** After the quick trial the chart-check launcher's
last line says "Done. Send back EightMax-5.34-chart-check-results.zip". A quick trial writes
`EightMax-5.34-chart-check-quick-results.zip`, and the line just above names that file correctly. WINDOWS-CI-5.34.md
reported this fault. The 5.34 kit ships byte for byte in 5.35, so the line is unchanged. In a full run the name is right.

**Other workflows.** No other workflow ran for this commit.

What this shows:
* the delivered 5.35 archive runs on a Windows machine;
* every check of `validate_windows535.ps1` passes there, the six 5.35 checks of the R2 library and its records included;
* the 5.34 chart-check launcher and the 5.33 round-2 launcher still run end to end in quick mode from the 5.35 archive,
  inside the thread limit, with PowerShell 5.1;
* the lock and the busy checks still refuse with exit 3 and say why.

What it does not show:
* anything about your PC or its GPU;
* whether R2 is a better chart. It says only that the shipped library is the recorded one. Rule F4 failed, and the
  page still shows 5.18 first;
* the full chart check (1,440 solves) or round 2.

Nothing in this file is evidence about your PC.
