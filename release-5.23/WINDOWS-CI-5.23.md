# EightMax 5.23: the delivered archive on a hosted Windows runner

Workflow `eightmax-5.23-windows.yml`, run 47011322508, commit `b3c1c27`. The run used the **delivered** archive
`EightMax-Windows-5.23.zip` (SHA-256 `16098999f8ee8cb71f515ef2c966ce9c8f30e921275f1782e34af63ec20f78fe`). The workflow
checked it against the identity file and extracted it into an empty folder. Windows PowerShell 5.1. The job logs are
in `windows-ci/`.

A hosted runner is a virtual machine with no GPU. These runs are evidence about Windows and the Windows programs, not
about your PC. **Nothing here decides the two measurements.**

## Job "launcher" (143929637501): success

Machine: Windows Server 2025 Datacenter 10.0.26100, Intel Xeon Platinum 8573C, 4 logical processors, 16 GiB.

* `Run 5.11 to 5.23 validation.bat`: **exit 0**.
  * The self-tests of `mwcli.exe`: every check passed.
  * The script: **490 passed, 0 failed, 2 skipped, 0 untested**. The two skips are the CUDA section and the OpenCL
    section, because the runner has no GPU.
* Section "5.23": **3 of 3 gates passed**:
  * `--memory523` saves the four Linux states;
  * G1 with 4 threads, 4 of 4: the state equals the final checkpoint of `--monitor`;
  * the measurement check, exit 0 in 262 s.
  * Information: at 224 MiB, turn8-all with the default trainer peaks at 217 MiB.
* `Run 5.23 measurement check.bat`: **exit 0** ("Measurement check: 1,024 s part exit 0, memory part exit 0: PASSED").

## Job "memory" (143929637839): success (information only)

`Run 5.23 memory measurement.bat` ran in full on an AMD EPYC 7763 with 4 logical processors and 16 GiB. Each run used
`mwcli.exe --memory523` (train, then export the state once). **All 12 runs ended at the table limit.**

| study | budget MiB | default peak MiB | rbes peak MiB |
|---|---:|---:|---:|
| turn8-all | 1,024 | 1,173 | 1,057 |
| river8-all | 1,024 | 1,064 | 1,081 |
| turn8-all | 1,536 | 1,419 | 1,273 |
| river8-all | 1,536 | 1,310 | 1,304 |
| turn8-all | 2,048 | 2,247 | 2,104 |
| river8-all | 2,048 | 2,084 | 2,133 |

rbes minus default stays within −146 to +48 MiB. The largest peak is 2,247 MiB.

On this virtual machine, the rule of the plan would read "M1a and M1b hold at all three budgets: remove the
1,536 MiB cap". **That is information, not the decision.** The plan decides on your PC, which has 24 logical
processors; more threads can mean a larger peak.
