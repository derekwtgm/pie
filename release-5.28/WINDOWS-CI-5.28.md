# EightMax 5.28 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.28-windows.yml`, run 47727463963, job `launcher` (146328920294): **success**.
Log: `windows-ci/launcher-job-146328920294.log.gz`. The run took place on 2026-12-07 from 01:12 to 02:20 UTC.

Machine: Microsoft Windows Server 2025 Datacenter 10.0.26100, an AMD EPYC 9V74 with 4 logical processors, 16 GiB and no
GPU. It is a virtual machine, **not your PC.**

The job used the **delivered archive**:
* its SHA-256, `b7687840cbdc26d3bc1a4e883a6f20f2de6bc003dbdab1cd2b683b9c6c82c4cd`, equals the identity file's;
* it was extracted into an empty folder;
* `mwcli.exe --build-id` printed `EightMaxBuild=ee17ef09049f0c67`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.28 validation.bat` | **510 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: all 7,597 files match. It printed "Thread limit: 2 of 4 logical processors" |
| section "5.28": `mwcli.exe` trains the page's raked heads-up flop study with rbes (`trainer-rule-5.28-v1`) and writes a cash state | passed (exit 0) |
| section "5.28": the page carries `trainer-rule-5.28-v1` and the chart model `cash-5.28-pt-v1` with its library | passed |
| section "5.28": the chart libraries of 5.18, 5.19 and 5.20 keep their bytes; `lib_deeplib528.js` has those of 5.28 | passed |
| section "5.28": the thread limit is read, a bad value is refused with its reason, and a program started inside a limit inherits it | passed (`EIGHTMAX_THREADS=2` gives 2, `all` gives 4 of 4, `two` is refused with the reason; a program started inside a limit of 1 ran with affinity 1; `threadlimit.ps1` printed `EMLIMIT 3 2 4 1`) |
| section "5.28": `plan-5.28.json`, `CONVERGENCE-5.28.md` and `WINDOWS-CI-5.27.md` are in the folder | passed |
| section "5.24": `allow_defender524.ps1 -CheckOnly` | passed |
| `Run 5.27 cash checks on this PC.bat -Quick -Threads 2`, with Node.js taken off the path | exit status 0; details below the table |
| thread limit check on that run (a watcher recorded the processor affinity of every `node` and `mwcli` process it saw) | **PASS**: 18 processes, every one with affinity `0x3` (2 processors); the progress log says "thread limit 2: item 14 1 seed(s) at a time, item 12 1 flop solve(s) at a time" |
| `Run 5.23 measurement check.bat` with the 5.28 build | exit status 0; it printed "Thread limit: 2 of 4 logical processors, from default (half of the logical processors)"; L1 self-check 12 of 12 identical |

**The quick run of the cash checks.** The launcher downloaded Node.js 22.23.5, checked its SHA-256, and ran every step of
the quick form inside a limit of 2 processors:
* **the calibration:** in seconds per million deals for the plain and raked arms, default 8.22 and 7.67, rbes 35.51
  and 36.09 (slower than on the 5.27 run, which used all 4 processors);
* **rbes, seed 5201, at 1M deals:** 0.72157, 0.65131 and 0.75918, the Linux values and the 5.27 run's to every printed
  digit, so the limit changed the time and not the result;
* **rule P0;**
* **one flop solve of item 12:** JhJsTd, 90 iterations, E[R] 0.6612 bb, as on Linux, in 406 s (369 s in the 5.27 run
  without a limit).

The quick run decides nothing.

**The old workflow.** `.github/workflows/windows.yml` (release 2.9) was removed in 5.28 (item 6); no run of it was
started by this push. This run was the only workflow run for the delivery commit.

What this shows: the delivered archive runs on a Windows machine, and a launcher's thread limit reaches every program it
starts. What it does not show: whether the default limit (half of the logical processors, 12 on your PC) prevents the
restarts you saw. Nothing in this file is evidence about your PC.
