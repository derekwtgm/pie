# EightMax 5.34 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.34-windows.yml`. It ran once, on the push of the delivery commit `de77cca`,
and **passed**. It used a GitHub-hosted virtual machine:
* Microsoft Windows Server 2025 Datacenter 10.0.26100;
* Intel Xeon Platinum 8370C at 2.80 GHz, 4 logical processors;
* 16 GiB of memory and no GPU;
* Windows PowerShell 5.1.26100.

It is **not your PC.**

## Run 48676002193, job 149614071430: **success**

The log is `windows-ci/launcher-job-149614071430.log.gz`, as GitHub served it. The run lasted from 2026-12-10 23:49
to 2026-12-11 01:20 UTC.

The job used the **delivered archive**:
* its SHA-256, `bae9a3d5d95b3bd74b7851bb1353206c26185fdcb87a87bdf5adf378d752fe17`, equals the identity file's;
* it was extracted into an empty folder;
* `mwcli.exe --build-id` gives `EightMaxBuild=93c7fae24fb09741`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.34 validation.bat` (63 minutes), with no other EightMax launcher running | **543 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** The 14 self-tests of `mwcli.exe` (5.7 to 5.20) each say "every check passed". Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: all 8,204 files match. `EightMax-5.34-results.zip` written (16 files) |
| section "5.34", 6 checks | **6 of 6 passed**: the chart-check kit matches its manifest (8 pots at R1's ranges: 7 for part 1, UTG Raise 2 / BB Call 1 for part 2; refset-5.34-v1; flopset-5.32-v1); refset-5.34-v1 has 164 distinct flops, none of the 292 excluded (the 164 of 5.26 and the 128 of flopset-5.32-v1); **the lock** (while round 2 holds it the chart check exits 3 and names the holder; after release it runs; the chart check runs the busy check, then takes the lock); **the busy check** (a stand-in chart check running: exit 3, naming the chart check; stopped: exit 0; the validation launcher runs the check); the round-2 kit of 5.33, its runner, lock, busy check and the library of pf-5.31-fs-v1, byte for byte (17 files); the release files |
| sections "5.11" to "5.33" | every check passed, apart from the two GPU sections skipped above. The section "5.33" checks all passed again, the 5.33 busy check and lock included |
| `Run 5.34 chart check on this PC.bat -Quick -Threads 2`, Node.js taken off the path | **exit status 0.** The kit was checked (SHA-256 of its 5 files). 6 of the 164 solves of pot 1 (BTN Raise 2, BB Call 1), 2 at a time, took **10.1 minutes**: 60 to 80 iterations, 0.372% to 0.500% of the pot. The 6 solves are identical number for number to the development machine's. NOT COMPLETE (a quick trial). Zip written (9 files) |
| while the chart check ran: `Run 5.11 to 5.34 validation.bat` | **refused, exit 3**: "REFUSED: The validation of 5.11 to 5.34 does not run while the chart check of 5.34 runs (process 5024, 9936)." Nothing was run |
| while the chart check ran: `Run 5.33 round 2 on this PC.bat -Quick` (same folder) | **refused, exit 3** by the shared lock: "REFUSED: another EightMax PC launcher of this folder is running (the chart check of 5.34 …, process 5024)." Its work folder and zip were not touched, and the chart check kept running |
| `Run 5.33 round 2 on this PC.bat -Quick -Threads 2`, after the chart check | **exit status 0**: 6 of 128 solves of pot 1 in 8.0 minutes; NOT COMPLETE (a quick trial); zip written (10 files) |
| while round 2 ran: `Run 5.34 chart check on this PC.bat -Quick` | **refused, exit 3**: "REFUSED: The chart check of 5.34 does not run while round 2 of 5.33 runs (process 3712, 5944)." Its finished quick folder and zip were not changed, and round 2 kept running |
| while round 2 ran: `Run 5.11 to 5.34 validation.bat` | **refused, exit 3**, naming round 2 of 5.33 |
| thread limit (a watcher recorded the affinity of every `node` and `mwcli` process) | **PASS**: 14 `node` processes, every one with affinity `0x3` (2 processors) |
| `Run 5.23 measurement check.bat` with the 5.34 build | exit status 0; L1 self-check 12 of 12 identical: PASSED; QUICK TRIAL: no decision |
| Result | success: every launcher returned 0, both busy checks refused, the zips were written and the thread-limit check passed |

**Times on this runner.** Development machine (Linux, `-Threads 2`) against this runner:

| Quick trial | Development machine | This runner | Ratio |
|---|---:|---:|---:|
| Chart check | 7.5 min | 10.1 min | 1.35 |
| Round 2 | 6.3 min | 8.0 min | 1.27 |

These times say nothing about your PC. The estimate for your PC (about 6.4 hours) comes from your own Stage A and round-2
seconds (FINAL-REPORT-5.34.md).

**Node.js.** Node.js was taken off the path before the chart check. The launchers then ran Node.js 22.23.5 from the
folder the kits share (`source\tools\kit529\node`); the refused round-2 launcher says "downloaded earlier". The line of the download and its SHA-256
check is in `chartcheck-console.txt`, which only the run's uploaded reports hold. The job log shows only the last 30
lines of that file. The reports could not be fetched from here: the network of this environment does not allow the
host that serves them. They stay on the run's page on GitHub for the retention period.

**One fault found here: a wrong file name in the quick trial's last line.** After the quick trial, the launcher's last line said "Done.
Send back EightMax-5.34-chart-check-results.zip". A quick trial writes `EightMax-5.34-chart-check-quick-results.zip`,
and the line just above names that file correctly. The shipped 5.33 round-2 launcher does the same. In a full run, as
you will run it, the name is right. It is not fixed in 5.34: fixing it would change the archive.

**Other workflows.** No other workflow ran for this commit.

What this shows:
* the delivered 5.34 archive runs on a Windows machine;
* every check of `validate_windows534.ps1` passes there, the lock and the busy check of 5.34 included;
* the chart-check launcher runs end to end in quick mode, inside the thread limit, with PowerShell 5.1. Its 6 solves
  match the development machine's number for number;
* while the chart check runs, the validation launcher and the round-2 launcher of the same folder refuse with exit 3
  and say why;
* while round 2 runs, the chart check and the validation launcher refuse in the same way.

What it does not show:
* anything about your PC or its GPU;
* the full chart check (1,440 solves);
* any value of G534 or of the retest.

Not tried here: the 5.33 and 5.32 launchers started from a **different** folder while the chart check runs. They
would not be refused, as WINDOWS-TESTS-5.34.md says. Nothing in this file is evidence about your PC.
