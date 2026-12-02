# EightMax 5.22 on a hosted Windows runner

This is not your PC and not a GPU test. It is Windows Server 2025 on a GitHub-hosted virtual machine (4 logical
processors, 16 GiB, no NVIDIA device, **no OpenCL platform**). Nothing here is evidence about a graphics card, and
nothing here runs the interface by hand.

## The delivered archive

Workflow `eightmax-5.22-windows.yml`, run 46826953439, job 143274275850, commit `1dc94b5`. Archive SHA-256
`08d9574e49fa95b6427c4e06c0176648fd84b29593fe0fbaa857e856aa331359`, equal to the identity file; build
`f238e05a4e03243f`. Windows Server 2025, AMD EPYC 7763, 4 logical processors, 16 GiB, Windows PowerShell 5.1.

| Launcher | Result |
|---|---|
| `Run 5.11 to 5.22 validation.bat` | **exit 0.** The fourteen self-tests: every check passed. The script, every section: **487 passed, 0 failed, 2 skipped, 0 untested** (the skips: the CUDA section and the OpenCL section of method exact-hu). Section "5.22": **7 of 7** (L1 12 of 12 in 234 s) |

Log: `windows-ci/job-143274275850-delivered.log.gz`.

The repository-root workflow "Windows build, release and verification" (it builds and tests the 2.9 tree at the root
of the repository) failed on these pushes, as it has on every push since 5.19; it does not test this release.

## The pre-release run (before packaging the documents)

Workflow `eightmax-5.22-windows.yml`, run 46810820028, job 143220268120, commit `381f5ee`. Archive: the pre-release
archive of build `f238e05a4e03243f` (`ci/EightMax-5.22-prerelease.zip`, SHA-256
`9280b1412cdaf94edeb9d8d79a81c550fe9689cd537002e93474d09842d32ef9`). It holds the same programs, scripts and reference
files as the delivered archive. The delivered archive differs only in the final documents, which the build
identifier does not cover. Windows Server 2025 Datacenter 10.0.26100, Intel Xeon 6973P-C, 4 logical processors,
16 GiB, Windows PowerShell 5.1.

| Launcher | Result |
|---|---|
| `Run 5.11 to 5.22 validation.bat` | **exit 0.** The fourteen self-tests of `mwcli.exe`: every check passed (5.17: its OpenCL checks skipped, no OpenCL GPU). The script, every section: **487 passed, 0 failed, 2 skipped, 0 untested**; the skips are the CUDA section and the OpenCL section of method exact-hu |

Section "5.22", 7 of 7 passed:

* the page holds the one table of position names;
* `mwcli.exe` names the six seats UTG, HJ, CO, BTN, SB, BB in its exported report;
* the page holds the trainer rule and the Trainer setting;
* the rbes state (`b070d363…`) and the default state (`1465a1ad…`) of the reference study equal the Linux states;
* a frozen rbes batch writes `9564e0c4…` with 1 thread and with 4;
* `EightMax.exe` gives the rbes study the identifier the page computes (`ecbe5cecfb9fd704`) and keeps the default
  study identifier of 5.21 (`45d260a84136ed68`);
* L1 of the long comparison: 12 of 12 values equal the 5.13 Linux build (191 s).

Information: 224 MiB with 4 threads, 20 s each, peak 355.4 MiB with the default trainer and 357.2 MiB with rbes. The
host ran its **AVX2 build**, the one your i7-13700F will use.

Log: `windows-ci/job-143220268120-prerelease.log.gz` (also in the archive, under `validation/5.22/windows-ci`).
