# EightMax 5.21 on a hosted Windows runner

This is not your PC and not a GPU test. It is Windows Server 2025 on a GitHub-hosted virtual machine (4 logical
processors, 16 GiB, no NVIDIA device, **no OpenCL platform**). Nothing here is evidence about a graphics card, and
nothing here runs the interface by hand.

## The run

Workflow `eightmax-5.21-windows.yml`, run 46718151058, job 142895863222, commit `fc9a8d4`. Archive: the pre-release
archive of build `a03b4ec393af1d3a` (`ci/EightMax-5.21-prerelease.zip`, SHA-256
`e34470a62d3f429ab5301aaf8e7645fbb194c6f84ef8b4e5d52bad4290e82675`). It holds the same programs, scripts and reference
files as the delivered archive; the delivered archive differs in the final documents only (the build identifier does
not cover documents). Windows Server 2025 Datacenter 10.0.26100, AMD EPYC 7763, 4 logical processors, 16 GiB,
Windows PowerShell 5.1.

| Launcher | Result |
|---|---|
| `Run 5.11 to 5.21 validation.bat` | **exit 0.** The fourteen self-tests of `mwcli.exe`: every check passed (5.17: its OpenCL checks skipped, no OpenCL GPU). The script, every section: **480 passed, 0 failed, 2 skipped, 0 untested**; the skips are the CUDA section and the OpenCL section of method exact-hu |

Section "fixes 5.21", 7 of 7 passed: the host's study identifiers of the shipped bounty, future-hands and satellite
studies equal the Linux ones; the page holds the import fix, the Compact warning and the Fast preset with Detailed;
`/api/check64` answered at all seven checkpoints of the four presets with one thread and with four; rule A2 (largest
|float32 - double| 1.1e-5 points of the pot, limit 1e-3), rule A1 (every interval overlaps the JavaScript interval
recorded on Linux) and rule A3 held. The host ran its **AVX2 build**, the one your i7-13700F will use.

The launcher wrote `EightMax-5.21-results.zip`. The log: `windows-ci/job-142895863222-prerelease.log.gz`.

The repository-root workflow "Windows build, release and verification" (it builds and tests the 2.9 tree at the root
of the repository) failed on these pushes, as it has on every push of 5.19 and 5.20; it does not test this release.
