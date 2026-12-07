# EightMax 5.30: the 5.29 validation on your PC, checked

The input is `EightMax-5.29-results.zip`, the file you sent after running `Run 5.11 to 5.29 validation.bat`. Its
SHA-256 is `fb66496d085d7519b4bbab6847413c63131c755135fc5539582bba2a9a706cf6` and it holds 17 files. It was read on
the development machine. The rule is the validation script's own: every gate check must pass, and none may be untested.

| What | Recorded in the file | Verdict |
|---|---|---|
| Machine | Windows 11 Home (10.0.26300); i7-13700F with 24 logical processors; 15.8 GiB; RTX 4060 Ti; no Wine or virtual-machine indicator | your PC |
| Build | every report names `56cd95a5373d0269` (5.29) | the delivered 5.29 |
| `validate_windows529.ps1`, full run | 530 passed, 0 failed, 0 skipped, 0 untested; gate failures 0; `allGatesPassed` true; the script ran to its end in 2,620 s | **PASSED** |
| Section "5.29" | all 5 checks passed (details below) | **PASSED** |
| Self-tests of `mwcli.exe` (5.7 to 5.20, 14 files) | every file has 0 failed. Passed counts: 5.7: 28, 5.7.1: 24, 5.8: 33, 5.9: 32, 5.10: 21, 5.11: 26, 5.12: 8, 5.13: 14, 5.14: 7, 5.15: 12, 5.16: 6, 5.17: 13 (0 skipped), 5.18: 8, 5.20: 105 | **PASSED** |
| GPU | `hardware-validation.json`: GPU execution verified on the physical NVIDIA card. The OpenCL checks of 5.17 ran on the RTX 4060 Ti, and the arithmetic probe gave 20,480 values identical to the CPU | **PASSED** |

The five checks of section "5.29":

* **The three-way flop of the kit.** `mwcli.exe` trained it and gave the per-hand values of the first seat to act.
  * It gave the same state on 1 thread and on 2.
  * The first hand's value is −1.1503598643109767. The Linux build of 5.29 gives exactly that number for the same spec
    and budget; this was re-run on the development machine for this check.
* **The page.** It carries `pf-5.29-3w-v1` and no library 5.29.
* **The chart libraries.** They keep their bytes.
* **The kit.** It is complete: 32 flops in set F and 32 in set H, 64 distinct.
* **The plan and reports.** They are in the folder.

## Notes

* **What this file is.** It is the validation run. It is not the 5.29 three-way kit
  (`Run 5.29 three-way check on this PC.bat`). The kit's `EightMax-5.29-pc-results.zip` has not arrived, so the
  verdicts of items 7 to 9 of 5.29 (C7, F8, H8, S9) are still open. 5.30 ships that kit unchanged. The
  Windows section "5.30" and the B0 check confirm it keeps its bytes.
* **What changes in 5.30 because of this file.** Nothing. It is filed byte for byte in `release-5.29/pc-results/`.

No percentage of GTO is stated.
