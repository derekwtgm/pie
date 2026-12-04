# EightMax 5.25 on your PC: run 1

`your-pc/EightMax-5.25-results.zip` (sent back after the run). Windows 11 Home, i7-13700F with 24 logical
processors, 15.8 GiB, RTX 4060 Ti; physical Windows (no Wine or virtual-machine indicator). Build `4479fa8a974291e7`
(mwcli.exe, EightMax.exe and the desktop host); `SHA256SUMS.txt`: 7,176 files match. 2026-12-03, 20:25 to 20:52 local
time (1,572 s). `Allow EightMax programs in Defender.bat` was run first.

**`Run 5.11 to 5.25 validation.bat`: 511 passed, 0 failed (gate 0), 0 skipped, 0 untested.** The script ran to its end.
Every section of 5.11 to 5.25 passed, so this is also the first run of 5.24 on your PC.

| Section | Result on your PC |
|---|---|
| 5.25: BB in the First in row, disabled, "BB wins if everyone folds"; WINDOWS-CI-5.24.md and DEFENDER-REPORT-5.25.md; the 5.25 kits (40 of 40 specs) | passed |
| 5.24: the page holds the rule; the Automatic study at 2,048 MiB (rbes) trains to the Linux state with 1 and 24 threads; `allow_defender524.ps1 -CheckOnly` 4 of 4 | passed |
| 5.23: `--memory523` states equal the Linux states; G1; the measurement check (quick form) | passed |
| GPU (CUDA): CPU against CUDA bit for bit; CPU, Automatic, Hybrid and GPU-Preferred identical | passed (5 hardware checks) |
| 5.17 exact best response on the OpenCL GPU (RTX 4060 Ti): kernel compiled by the driver, 20,480 probe values identical to the CPU, an altered device value is caught | passed |
| the 17 self-tests of mwcli.exe | passed |

What this does not cover: the two optional 5.25 measurements (`Run 5.25 rbes uniform check.bat`, which holds the one
open verdict of 5.25, item 2 part 2; `Run 5.25 grouped rbes comparison.bat`, information only) have not been run.
