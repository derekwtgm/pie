# EightMax 5.20 on a hosted Windows runner

This is not your PC and not a GPU test. It is Windows Server 2025 on a GitHub-hosted virtual machine (4 logical
processors, 16 GiB, no NVIDIA device, **no OpenCL platform**). The launchers themselves say that such a report does
not count as physical Windows validation. Nothing here is evidence about a graphics card, and nothing here runs the
interface by hand (WINDOWS-TESTS-5.20.md, step 3).

## The delivered archive

Run 46671782060, job 142728677741, commit 305495a. Archive SHA-256
`5d65f72b2699dfd2bd7af5d7db7eb5a8f41db03acd0e088376fe5a7cd51e1794`, equal to the identity file; build `85e8d7f80087729b`.
Intel Xeon Platinum 8573C.

| Launcher | Result |
|---|---|
| `Run 5.20 focused validation.bat` | exit 0. 280 passed, 0 failed, 1 skipped, 0 untested. The skip is the OpenCL GPU section |
| `Run 5.20 Windows validation.bat` | exit 0. 473 passed, 0 failed, 2 skipped, 0 untested. The skips are the OpenCL GPU section and the CUDA section: nothing about the GPU was tested |

The section "cash 5.20", in both launchers, passed every check: `mwcli --selftest520` exit 0, and all 105 of its
checks in the report; the interface file and the page `EightMax.exe` serves hold the 5.20 chart library, and
`source/web/lib_deeplib520.js` is the file of the manifest; the raked heads-up river spot solved through
`EightMax.exe` gives the frequencies of the closed form, and its solution is saved as `EM8SOL3` and loaded again with
its rake; the two raked multiway studies give the Linux state for 1, 2 and 4 threads, and in frozen batches one state
for every thread count and processing mode (the processing modes that use a GPU fall back to the processor here).

## Earlier runs (pre-release trees, which have no checksum file and fail that one check by construction)

| Run | Build | Result |
|---|---|---|
| 46619106271 (job 142543836620), AMD EPYC 7763 | `85e8d7f80087729b` (delivered) | focused 279 passed, 1 failed, 1 skipped; full 472 passed, 1 failed, 2 skipped |
| 46613028218 (job 142522817587) | `26a9b0fcccaf05e3` (first candidate, withdrawn) | cancelled before the end, superseded by the second candidate |

The first candidate was withdrawn because test 47 of the regression suite (`tests/multiway.test.js`, "A three-way
preflop node transfers its live ranges, pot and action order into the flop solver") failed on it: two cash helpers of
`web/app.js` sat outside the block of the page that the test copies. They were moved inside it, with no change in
behaviour, and that made the build `85e8d7f80087729b`. The reports in the archive do not mention this candidate.

Logs: `windows-ci/`.
