# EightMax 5.25 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.25-windows.yml`, run 47249995651, job `launcher` (144762986112): **success**.
Log: `windows-ci/launcher-job-144762986112.log.gz`. 2026-12-04, 02:14 to 03:00 UTC.

Machine: Microsoft Windows Server 2025 Datacenter 10.0.26100, AMD EPYC 9V45 with 4 logical processors, 16 GiB, no GPU
(Hyper-V video). A virtual machine; **not your PC.**

The job used the **delivered archive**: its SHA-256 `4309cb7a0de1ce2a8f2b6834b8ee9276850c62c7ba2099685cb10dcfc75620bd`
equals the identity file's, it was extracted into an empty folder, and `mwcli.exe --build-id` printed
`EightMaxBuild=4479fa8a974291e7`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.25 validation.bat` | **496 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the GPU sections (no GPU on the runner). `SHA256SUMS.txt`: 7,176 files match |
| section "5.25": BB in the First in row of the shipped page, disabled, with "BB wins if everyone folds" | passed |
| section "5.25": `WINDOWS-CI-5.24.md` and `DEFENDER-REPORT-5.25.md` in the folder | passed |
| section "5.25": the 5.25 kits and their 40 specs present | passed |
| section "5.24": `allow_defender524.ps1 -CheckOnly` | passed, 4 of 4 (the check that PowerShell could not run on the development machine) |
| `Run 5.25 rbes uniform check.bat -Quick -Jobs 2` | exit status 0; errors 0; "QUICK TRIAL: no decision" (5145 and 5139 at 1/1000 of the deals) |
| `Run 5.23 measurement check.bat` with the 5.25 build (plan-5.25.json, amendment 3) | exit status 0 |
| `Run 5.25 grouped rbes comparison.bat -Quick -Jobs 2` | exit status 0; eqtime's L1 self-check 12 of 12 identical; "QUICK TRIAL: no decision" |

The quick uniform runs printed NashConv 0.010584448 (5139, 137,832 deals) and 0.007163401 (5145, 139,166 deals); the
Linux eqtime of this build gives 0.010584448343 and 0.007163400660 at the same counts, equal to the nine printed digits
(the full bits are in the run's artifact, which could not be downloaded to the development machine).

The quick trials decide nothing. Nothing in this file is evidence about your PC.
