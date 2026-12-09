# EightMax 5.33 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.33-windows.yml`. It ran twice: **the first run failed, the second passed.** Each used a
GitHub-hosted virtual machine (Microsoft Windows Server 2025 Datacenter, 4 logical processors, 16 GiB, no GPU). It is **not your PC.**

## Run 1: 48370152773, job 148539864215: **failure**

Log: `windows-ci/launcher-job-148539864215.log.gz`. The run took place on 2026-12-09 from 18:08 to 19:16 UTC, on the push
of commit `f3e5e65`. That commit held build `fe2d163df4f1eb4a`, archive `be764f92…8e860be0`, which is no longer
delivered. The processor was an AMD EPYC 9V74.

| Step | Result |
|---|---|
| `Run 5.11 to 5.33 validation.bat` (54 minutes) | **535 passed, 2 failed, 2 skipped; exit status 1.** Both failures are in section "5.33" and both are faults of my script, not of what it checks (below). Skipped: the OpenCL and CUDA sections (no GPU). `SHA256SUMS.txt`: all 8,111 files match |
| section "5.33" | **5 of 7 passed**: the library (SHA-256, 8 pots, not shown first, on the page); the other libraries unchanged; the round-2 kit; **the lock** (held as the three-way test holds it: round 2 exit 3 and names the holder; released: exit 0); the files. **Failed:** the busy check ("You cannot call a method on a null-valued expression") and the 5.32 kits ("Cannot convert value … to type System.Int32") |
| round 2 `-Quick -Threads 2`, Node.js off the path | **exit status 0.** 6 of 128 solves of pot 1 in 5.5 minutes (0.87 times the development machine's 6.3 minutes), NOT COMPLETE (a quick trial), zip written |
| while round 2 ran: `Run 5.11 to 5.33 validation.bat` | **refused, exit 3**: "REFUSED: The validation of 5.11 to 5.33 does not run while round 2 of 5.33 runs (process 4728, 2864)." Nothing was run |
| while round 2 ran: `Run 5.32 three-way test on this PC.bat -Quick` | its exit status was **not recorded** (workflow fault, below) |
| `Run 5.32 three-way test on this PC.bat -Quick -Threads 2` | exit status 0; P532 PASS (22 pots, 11,154 shares, 0 different); P29 identical; H532 NO VERDICT (a quick trial) |
| while the three-way test ran: round 2 and the validation launcher | both named the three-way test in their refusal; the validation launcher exited 3. Round 2's exit status was **not recorded** (workflow fault, below) |
| thread limit | **PASS**: 14 processes (8 node, 6 mwcli), every one with affinity `0x3` |
| `Run 5.23 measurement check.bat` with the 5.33 build | exit status 0; L1 self-check 12 of 12 identical: PASSED; QUICK TRIAL: no decision |

**The two faults in section "5.33".**
* **The busy check.** With the stand-in process stopped, the busy check rightly prints nothing and exits 0. My script
  read that empty output with `Get-Content -Raw`, which gives null in Windows PowerShell 5.1, and then called
  `.Contains()` on it. The check crashed before its verdict.
* **The 5.32 kits.** All 20 files were hashed. The line that reports the result began with a number
  (`$want.Count + ' files…'`), so PowerShell tried to read the rest of the text as a number.

Your validation launcher would have exited 1 the same way. Both are fixed in `launchers/make_script533.py`, and `v533`
has a new test that finds both. The tree was built again (`c120f595c7f7c533`) and every check was run again
(VALIDATION-5.33.md, section 4).

**The workflow's fault.** Inside its helper that starts a launcher expected to be refused, the last 8 console lines
were written into the helper's return value. So the workflow read a console line where the exit code should be, and
both of its refusal checks said FAIL. The console text in the log shows the refusals happened. The helper now sends
those lines to the log only, and run 2 records the exit codes.

## Run 2: 48420433565, job 148719896404: **success**

Log: `windows-ci/launcher-job-148719896404.log.gz`. The run took place on 2026-12-09 from 22:27 to 23:47 UTC, on the push
of commit `9cb9fab`, at the first try. The processor was an AMD EPYC 7763.

The job used the **delivered archive**:
* its SHA-256, `914bebefc75992f77ba6565b8685d61315c1008b08fb344803a3179186978c0b`, equals the identity file's;
* it was extracted into an empty folder;
* the build is `c120f595c7f7c533`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.33 validation.bat` (63 minutes), with no other EightMax launcher running | **537 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: all 8,112 files match |
| section "5.33", 7 checks | **7 of 7 passed**: the library (SHA-256 `874dd0e8…`, six-max 25 bb, 8 pots, not shown first, on the page with the chart choice); the other libraries unchanged and no other shipped; the round-2 kit (7 pots, flopset-5.32-v1); the lock (held as the three-way test holds it: round 2 exit 3, names the holder; released: exit 0); **the busy check** (stand-in for the three-way test running: exit 3 and names it; stopped: exit 0; the validation launcher runs the check); the Stage A and three-way kits of 5.32 byte for byte (20 files); the files |
| `Run 5.33 round 2 on this PC.bat -Quick -Threads 2`, Node.js taken off the path | **exit status 0.** Node.js 22.23.5 was downloaded in this run and its SHA-256 checked ("SHA-256 of the Node.js download matches"). 6 of 128 solves of pot 1 in 6.8 minutes (1.08 times the development machine's 6.3 minutes); NOT COMPLETE (a quick trial); zip written |
| while round 2 ran: `Run 5.11 to 5.33 validation.bat` | **refused, exit 3**: "REFUSED: The validation of 5.11 to 5.33 does not run while round 2 of 5.33 runs (process 7428, 7424)." Nothing was run |
| while round 2 ran: `Run 5.32 three-way test on this PC.bat -Quick` (same folder) | **refused, exit 3** by the lock: "REFUSED: the other 5.32 launcher is running (round 2 (Run 5.33 round 2 on this PC.bat) …)"; no work folder; round 2 kept running |
| `Run 5.32 three-way test on this PC.bat -Quick -Threads 2`, after round 2 | **exit status 0**; P532 PASS (22 pots, 11,154 shares, 0 different); P29 identical; H532 NO VERDICT (a quick trial); zip written |
| while the three-way test ran: `Run 5.33 round 2 on this PC.bat -Quick` | **refused, exit 3**: "REFUSED: Round 2 of 5.33 does not run while the three-way test of 5.32 runs (process 3168, 4124)."; the three-way test kept running |
| while the three-way test ran: `Run 5.11 to 5.33 validation.bat` | **refused, exit 3**, naming the three-way test |
| thread limit (a watcher recorded the affinity of every `node` and `mwcli` process) | **PASS**: 14 processes (8 node, 6 mwcli), every one with affinity `0x3` (2 processors) |
| `Run 5.23 measurement check.bat` with the 5.33 build | exit status 0; L1 self-check 12 of 12 identical: PASSED; QUICK TRIAL: no decision |

**Other workflows.** No other workflow ran for these commits.

What this shows:
* the delivered 5.33 archive runs on a Windows machine;
* every check of `validate_windows533.ps1` passes there, the lock and the busy check included;
* the round-2 launcher and the unchanged 5.32 three-way launcher run end to end in quick mode, inside the thread limit;
* while either runs, the validation launcher refuses with exit 3 and says why, and the other long launcher refuses too.

What it does not show: anything about your PC, its GPU, or the full round-2 run. Not tried here: the 5.32 launchers
started from a **different** folder while round 2 runs (they would not be refused; WINDOWS-TESTS-5.33.md says so).
Nothing in this file is evidence about your PC.
