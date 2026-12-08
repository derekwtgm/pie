# EightMax 5.31 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.31-windows.yml`, run 47963325297, job `launcher` (147130935872): **success**.
Log: `windows-ci/launcher-job-147130935872.log.gz`. The run took place on 2026-12-08 from 01:31 to 02:20 UTC. It started
on the push of the delivery commit (`f8ff637`), at the first try.

Machine: Microsoft Windows Server 2025 Datacenter 10.0.26100, an AMD EPYC 9V45 with 4 logical processors, 16 GiB and no
GPU. It is a virtual machine, **not your PC.**

The job used the **delivered archive**:
* its SHA-256, `ff4df729fa32363d0cc96f85ff3e93b06ea86537697320e98c5c54e3f0189b21`, equals the identity file's;
* it was extracted into an empty folder;
* `mwcli.exe --build-id` printed `EightMaxBuild=bdf1064554ad8e33`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.31 validation.bat` (42 minutes) | **523 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: all 7,899 files match. It printed "Thread limit: 2 of 4 logical processors" |
| section "5.31": `kit531/flopset.json` is flopset-5.31-v1 | passed: two disjoint sets of 64 flops, each 11 paired (weight 3,796), 3 monotone (1,144), 30 two-tone (10,296) and 20 rainbow (6,864), 22,100 in all; strata as tagged; no reference flop; 128 distinct; SHA-256 `56ff94ec…c93a2e12…bd93c24` as measured |
| section "5.31": no chart comes from the flop set | passed: the libraries of 5.18, 5.19, 5.20 and 5.28 keep their bytes; no other library; the page carries no library 5.31 |
| section "5.31": flopset-5.30-v1, `tools\pf530.js` and the 5.29 three-way kit are shipped unchanged | passed (nothing changed or missing) |
| section "5.31": `plan-5.31.json`, `CONVERGENCE-5.31.md` and `WINDOWS-CI-5.30.md` are in the folder | passed |
| section "5.30" (its first run anywhere, since the 5.30 job never started) | passed: 4 of 4 |
| section "5.28": the thread limit is read, a bad value is refused with its reason, and a program started inside a limit inherits it | passed |
| section "5.24": `allow_defender524.ps1 -CheckOnly` | passed: the four programs match `SHA256SUMS.txt` |
| `Run 5.29 three-way check on this PC.bat -Quick -Threads 2`, shipped unchanged, with the 5.31 build and Node.js taken off the path | exit status 0; it downloaded Node.js 22.23.5 and checked its SHA-256; one flop at 200,000 sampled deals in 0.2 minutes; C7 and S9 NO VERDICT (a quick trial), as they must; P29 PASS (a 0.0e+0 over 22 pots, b 1.7e-15 over 30 pots), as on the development machine |
| thread limit check on that run (a watcher recorded the processor affinity of every `node` and `mwcli` process it saw) | **PASS**: 7 processes, every one with affinity `0x3` (2 processors); the progress log says "thread limit 2: 1 flop solve(s) at a time with 2 thread(s) each" |
| `Run 5.23 measurement check.bat` with the 5.31 build | exit status 0; "Thread limit: 2 of 4 logical processors, from default (half of the logical processors)"; L1 self-check 12 of 12 identical: PASSED; QUICK TRIAL: no decision |

The quick run of the three-way kit also prints a range table at a fixed λ = 0.5. That value only exercises the tables:
it is **not a fitted value**, and its percentages are **not a result**. The quick run decides nothing.

**Other workflows.** No other workflow ran for the delivery commit. The commit that added this workflow carried
`[skip ci]` and started no run.

**The 5.30 runs.** Run 47900160072 (push) still shows startup_failure. Run 47900203918 (dispatched) still shows
"queued" with no job, 7 hours on. Asked to cancel it again, GitHub answered 409 "Cannot cancel a workflow run that has
not been queued yet". The 5.31 run, on the same repository and the same kind of runner, started at once and finished.
So the cause of 5.30's failure was not this repository's settings as they are now. This session cannot see the account
pages, so it cannot say what the cause was.

What this shows:
* the delivered 5.31 archive runs on a Windows machine;
* every check of `validate_windows531.ps1` passes there, the sections "5.30" and "5.31" included;
* the unchanged 5.29 kit still runs end to end on Windows with the 5.31 build, inside the thread limit.

What it does not show: anything about your PC, its GPU, or the full 5.29 three-way run you have under way. Nothing in
this file is evidence about your PC.
