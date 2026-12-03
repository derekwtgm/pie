# EightMax 5.24 on a hosted Windows runner

Workflow `.github/workflows/eightmax-5.24-windows.yml`, run 47133703681, job `launcher` (144349957741): **success**.
Log: `windows-ci/launcher-job-144349957741.log.gz`. 2026-12-03, about one hour.

Machine: Microsoft Windows Server 2025 Datacenter 10.0.26100, AMD EPYC 7763 with 4 logical processors, 16 GiB, no GPU
(Hyper-V video). A virtual machine; **not your PC.**

The job used the **delivered archive**: its SHA-256 `606165930b347bb4f6b24deb54906d27473e9e0f77ada1e2df3c09102bc827d1`
equals the identity file's, it was extracted into an empty folder, and `mwcli.exe --build-id` printed
`EightMaxBuild=78d3759b04b55a3b`.

| Step | Result |
|---|---|
| `Run 5.11 to 5.24 validation.bat` | **493 passed, 0 failed, 2 skipped, 0 untested; exit status 0.** Skipped: the GPU sections (no GPU on the runner) |
| section "5.24": the page holds the 5.24 rule | passed |
| section "5.24": the Automatic study at 2,048 MiB (rbes), 1 and 4 threads | passed, both `80b54b48…6e61`, the Linux state |
| section "5.24": `allow_defender524.ps1 -CheckOnly` | passed, 4 of 4 |
| `Run 5.23 measurement check.bat` with the 5.24 build (plan-5.24.json, amendment 1) | exit status 0 |
| `allow_defender524.ps1` in full mode, as administrator (information) | exit 0: one exclusion added per program, each the file of this release, "4 of 4 programs match SHA256SUMS.txt"; Defender listed exactly the four paths |

Information on the full-mode run: the runner's Defender service and antivirus were enabled, real-time protection was
off, and no program was quarantined, so the restore path was not exercised here (it is covered only with Defender
stubbed, `v524` T5). Nothing in this file is evidence about your PC.
