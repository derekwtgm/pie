# EightMax 5.26 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.26-windows.yml`, run 47321758477, job `launcher` (145002746051): **success**.
Log: `windows-ci/launcher-job-145002746051.log.gz`. 2026-12-04, 11:04 to 12:09 UTC.

Machine: Microsoft Windows Server 2025 Datacenter 10.0.26100, AMD EPYC 7763 with 4 logical processors, 16 GiB, no GPU
(Hyper-V video). A virtual machine; **not your PC.**

The job used the **delivered archive**: its SHA-256 `6e7c907429a3da751013289c642517199f0130e7f9e4ed43f063ae4ca85aefab`
equals the identity file's, it was extracted into an empty folder, and `mwcli.exe --build-id` printed
`EightMaxBuild=e9f3f2b92495fd33`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.26 validation.bat` | **500 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: 7,247 files match |
| section "5.26": the page carries `estShare3` | passed |
| section "5.26": the chart libraries of 5.18, 5.19 and 5.20 keep their bytes (the 5.18 charts stay first) | passed |
| section "5.26": the PC kit is complete and pins Node.js by SHA-256 | passed |
| section "5.26": `plan-5.26.json`, `CONVERGENCE-5.26.md`, `WINDOWS-CI-5.25.md` in the folder | passed |
| section "5.24": `allow_defender524.ps1 -CheckOnly` | passed, 4 of 4 |
| `Run 5.26 preflop fit on this PC.bat -Quick`, with Node.js taken off the path | exit status 0. The launcher downloaded Node.js 22.23.5 from nodejs.org, found its SHA-256 matching, and ran every step: chart E (1,000 iterations, 0.00046 bb, as on Linux), the 164 flops drawn identically, one three-way flop at 2 million deals (1.9 min, 4 threads). "item 10: NOT CONVERGED: no verdict" (half against full budget 2.16 points) |
| `Run 5.23 measurement check.bat` with the 5.26 build | exit status 0 |

The quick run decides nothing: one flop at 1/50 of the deals. At its end the launcher prints "Send back
EightMax-5.26-pc-results.zip" although a quick run names its file `EightMax-5.26-pc-quick-results.zip`; the full run
(the one you run) writes and names `EightMax-5.26-pc-results.zip`.

**The other workflow of the same push**, "Windows build, release and verification" (`.github/workflows/windows.yml` of
the repository root, from release 2.9), failed in its "Engine regressions" step (the 2.9 test "native host: /api/mw").
It is not an EightMax 5.x workflow. It failed on every one of its 69 runs among the last 100 workflow runs of the repository, including the 5.25
delivery, so the failure predates 5.26.

Nothing in this file is evidence about your PC.
