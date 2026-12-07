# EightMax 5.29 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.29-windows.yml`, run 47785239779, job `launcher` (146513726862): **success**.
Log: `windows-ci/launcher-job-146513726862.log.gz`. The run took place on 2026-12-07 from 08:57 to 09:58 UTC.

Machine: Microsoft Windows Server 2025 Datacenter 10.0.26100, an Intel Xeon 6973P-C with 4 logical processors, 16 GiB
and no GPU. It is a virtual machine, **not your PC.**

The job used the **delivered archive**:
* its SHA-256, `1834c78fe7e6beadf994156d53f50b206339dce7b7f519ff5e56609e0c3d7152`, equals the identity file's;
* it was extracted into an empty folder;
* `mwcli.exe --build-id` printed `EightMaxBuild=56cd95a5373d0269`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.29 validation.bat` (51 minutes) | **515 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: all 7,746 files match. It printed "Thread limit: 2 of 4 logical processors" |
| section "5.29": `mwcli.exe` trains a three-way flop of the kit (pot 1, flop 0, per-deal action streams) and gives the per-hand values of the first seat to act | passed: exit 0; **on 2 threads the same state as on 1**; 4 hands valued |
| section "5.29": the page carries the chart model `pf-5.29-3w-v1` and no library 5.29 (the 5.18 charts stay first) | passed |
| section "5.29": the chart libraries of 5.18, 5.19, 5.20 and 5.28 keep their bytes | passed (none changed) |
| section "5.29": the PC kit of items 7 to 9 is complete and pins Node.js by SHA-256 | passed (flops: 32 in set F, 32 in set H, 64 distinct) |
| section "5.29": `plan-5.29.json`, `CONVERGENCE-5.29.md` and `WINDOWS-CI-5.28.md` are in the folder | passed |
| section "5.28": the thread limit is read, a bad value is refused with its reason, and a program started inside a limit inherits it | passed |
| section "5.24": `allow_defender524.ps1 -CheckOnly` | passed |
| `Run 5.29 three-way check on this PC.bat -Quick -Threads 2`, with Node.js taken off the path | exit status 0; details below the table |
| thread limit check on that run (a watcher recorded the processor affinity of every `node` and `mwcli` process it saw) | **PASS**: 7 processes, every one with affinity `0x3` (2 processors); the progress log says "thread limit 2: 1 flop solve(s) at a time with 2 thread(s) each" |
| `Run 5.23 measurement check.bat` with the 5.29 build | exit status 0; it printed "Thread limit: 2 of 4 logical processors, from default (half of the logical processors)"; L1 self-check 12 of 12 identical: PASSED |

**The quick run of the three-way check.** The launcher downloaded Node.js 22.23.5, checked its SHA-256, and ran every
step of the quick form inside a limit of 2 processors, in about 2 minutes:
* **prep:** pot 1 (six-max 25 bb, CO Raise 2, SB Call 1.5, BB Call 1; the SB acts first after the flop), one flop of
  set F;
* **solve:** that flop at 200,000 sampled deals (the quick budget, not the plan's), in 0.2 minutes;
* **report:** C7 and S9 say NO VERDICT (a quick trial), as they must;
* **P29 on six-max 25 bb:** first3 = 0 rebuilds the shipped 5.18 chart's data string, identical; (a) 0 over 22 pots,
  (b) 1.7e-15 over 30 pots: **PASS**, the value the development machine gave;
* **range table:** printed for the six-max 25 bb chart at a fixed λ = 0.5. That value only exercises the tables. It is
  **not a fitted value**, and the percentages it prints (for example "SB call facing an open, BTN 3.3% -> 0.0%") are
  **not a result**.

The quick run decides nothing.

**Other workflows.** No other workflow ran for the delivery commit. The commit that added this workflow carried
`[skip ci]` and started no run.

What this shows:
* the delivered archive runs on a Windows machine;
* the 5.29 kit runs end to end on Windows from a fresh download of Node.js;
* its per-deal action streams give the same state on 1 and 2 threads under Windows;
* the launcher's thread limit reaches every program it starts.

What it does not show: the runtime, memory and stability of the full run on your PC (256 flop solves at 100 million
deals, about 10 to 20 hours at 6 solves of 2 threads), or any verdict of C7, F8, H8 or S9. Nothing in this file is
evidence about your PC.
