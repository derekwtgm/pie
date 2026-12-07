# EightMax 5.29: the 5.28 validation on your PC, checked

The input is `EightMax-5.28-results.zip`, the file you sent after running `Run 5.11 to 5.28 validation.bat`
(SHA-256 `8cca3719c9115937c5afd351c56d860b538e78d9a4caa45e99491662f4f5cb2e`, 17 files). It was read on the development
machine. The rule is the validation script's own: every gate check must pass, and none may be untested.

| What | Recorded in the file | Verdict |
|---|---|---|
| Machine | Windows 11 Home; i7-13700F, 24 logical processors; 15.8 GiB; RTX 4060 Ti; no Wine or virtual-machine indicator | your PC |
| Build | every report names `ee17ef09049f0c67` (5.28) | the delivered 5.28 |
| `validate_windows528.ps1`, full run | 525 passed, 0 failed, 0 skipped, 0 untested; gate failures 0; `allGatesPassed` true; the script ran to its end in 2,476 s | **PASSED** |
| Section "5.28" | all 5 checks passed: the raked flop rbes study trained; the page carries trainer-rule-5.28-v1, cash-5.28-pt-v1 and its library; the libraries keep their bytes; the thread limit (2, all, a bad value refused, a program inside a limit of 1 on 1 processor); the plan and reports in the folder | **PASSED** |
| Thread limit of this run | `EIGHTMAX_THREADS=12`: the default, half of 24 | as designed |
| Self-tests of `mwcli.exe` (5.7 to 5.20, 14 files) | every file: 0 failed (5.7: 28, 5.7.1: 24, 5.8: 33, 5.9: 32, 5.10: 21, 5.11: 26, 5.12: 8, 5.13: 14, 5.14: 7, 5.15: 12, 5.16: 6, 5.17: 13 with 0 skipped, 5.18: 8, 5.20: 105 passed) | **PASSED** |
| GPU | `hardware-validation.json`: passed, GPU execution verified; the OpenCL checks of 5.17 ran on the RTX 4060 Ti with the bits recorded on Linux | **PASSED** |

## Notes

* This is the first full validation on your PC inside the thread limit. Whether the limit stops the restarts under
  long full load is a different question: the validation run is not a long full load. The 5.29 kit is the first long run
  inside the limit.
* What changes in 5.29 because of this file: nothing. It is filed byte for byte in `release-5.28/pc-results/`.

No percentage of GTO is stated.
