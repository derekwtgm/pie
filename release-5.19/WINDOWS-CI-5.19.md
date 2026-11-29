# EightMax 5.19 on a hosted Windows runner

This is not your PC and not a GPU test. It is Windows Server 2025 on a GitHub-hosted virtual machine (4 logical
processors, 16 GiB, no NVIDIA device, **no OpenCL platform**). The launchers themselves say that such a report does
not count as physical Windows validation. Nothing here is evidence about a graphics card, and nothing here runs the
preflop chart model: that is JavaScript in the page (WINDOWS-TESTS-5.19.md, step 3).

## The delivered archive

Run 46201533919, job 141154605724, commit 3d966d9. Archive SHA-256
`b70b4f6534b82deb7442f69b66a04df03fb36d31bf24214236809243794afa7e`, equal to the identity file; build `eca9799e980fc6c0`.
AMD EPYC 7763.

| Launcher | Result |
|---|---|
| `Run 5.19 focused validation.bat` | exit 0. 164 passed, 0 failed, 1 skipped, 0 untested. The skip is the OpenCL GPU section |
| `Run 5.19 Windows validation.bat` | exit 0. 357 passed, 0 failed, 2 skipped, 0 untested. The skips are the OpenCL GPU section and the CUDA section: nothing about the GPU was tested |

The section "preflop 5.19", in both launchers: the interface file holds the chart library of model `pf-5.19-v1`; the
library file has the SHA-256 the manifest lists; the shipped chart model source is the 5.19 one.

## Earlier runs (pre-release trees, which have no checksum file and fail that one check by construction)

| Run | Build | Result |
|---|---|---|
| 46192018910 (job 141124742256), AMD EPYC 9V74 | `eca9799e980fc6c0` (delivered) | focused 163 passed, 1 failed, 1 skipped; full 356 passed, 1 failed, 2 skipped |
| 46182311540 (job 141094401057), AMD EPYC 7763 | `3597a635647372c7` (first candidate, withdrawn: VALIDATION-5.19.md, section 8) | the same counts |

Logs: `windows-ci/`.
