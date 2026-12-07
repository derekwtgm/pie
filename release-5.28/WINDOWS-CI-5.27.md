# EightMax 5.27 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.27-windows.yml`, run 47462884795, job `launcher` (145492455904): **success**.
Log: `windows-ci/launcher-job-145492455904.log.gz`. The run took place on 2026-12-05 from 01:40 to 02:40 UTC.

Machine: Microsoft Windows Server 2025 Datacenter 10.0.26100, an AMD EPYC 9V74 with 4 logical processors, 16 GiB and no
GPU (Hyper-V video). It is a virtual machine, **not your PC.**

The job used the **delivered archive**:
* its SHA-256, `2f4dee2aa930cfd015c5d1cad868e0bef685410c1ff290ba14531206366d359e`, equals the identity file's;
* it was extracted into an empty folder;
* `mwcli.exe --build-id` printed `EightMaxBuild=d3f1902d4b844639`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.27 validation.bat` | **505 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the OpenCL and CUDA sections (no GPU on the runner). `SHA256SUMS.txt`: all 7,496 files match |
| section "5.27": `mwcli.exe` refuses the item 16 study written without `potInputs`, with the reason, and trains it with them | passed (old.json exit 1, new.json exit 0) |
| section "5.27": the page writes `potInputs` and carries `cash-5.27-sl-v1` | passed |
| section "5.27": the chart libraries of 5.18, 5.19 and 5.20 keep their bytes | passed |
| section "5.27": the PC kit of items 12 and 14 is complete and pins Node.js by SHA-256 | passed |
| section "5.27": `plan-5.27.json`, `CONVERGENCE-5.27.md` and `WINDOWS-CI-5.26.md` are in the folder | passed |
| section "5.24": `allow_defender524.ps1 -CheckOnly` | passed, 4 of 4 |
| `Run 5.27 cash checks on this PC.bat -Quick`, with Node.js taken off the path | exit status 0; details below the table |
| `Run 5.23 measurement check.bat` with the 5.27 build | exit status 0 |

**The quick run of the cash checks.** The launcher downloaded Node.js 22.23.5 from nodejs.org, found its SHA-256
matching, and ran every step of the quick form:
* **the calibration:** in µs per deal for the plain and raked arms, default 6.98 and 6.79, rbes 33.37 and 33.01;
* **rbes, seed 5201:** at 0.5M and 1M deals, it gave 0.72157, 0.65131 and 0.75918 at 1M, the Linux values to every
  printed digit;
* **rule P0.**
* **one flop solve of item 12:** JhJsTd, 90 iterations, E[R] 0.6612 bb, as on Linux, in 369 s.

The quick run decides nothing, and it does not run the limped pot.

**The other workflow of the same push**, "Windows build, release and verification" (`.github/workflows/windows.yml` at
the repository root, from release 2.9), failed in its "Engine regressions" step. It is not an EightMax 5.x workflow.
It failed on all 99 of its completed runs among the last 100 of that workflow, including the 5.25 and 5.26
deliveries, so the failure predates 5.27.

Nothing in this file is evidence about your PC.
