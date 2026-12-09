# EightMax 5.31: your validation results, filed and checked

`EightMax-5.31-results.zip` is kept here byte for byte (SHA-256
`af300f7ff443eb0cf68319148292cbeb3487273beabc230c162518288ac1658d`, 235,401 bytes, 17 files). Filed during 5.32.

What it says, read from `Windows-validation-5.31.json` and `.txt` in the zip:
* **Build** `bdf1064554ad8e33`, version 5.31: the delivered 5.31.
* **Machine:** physical Windows 11 Home (no Wine or virtual-machine indicator), 13th Gen Intel Core i7-13700F, 24 logical
  processors, 15.8 GiB, NVIDIA GeForce RTX 4060 Ti.
* **Full run** (not -Quick), 2026-12-08 06:34 to 06:56 local time, 1,322.8 s. The script ran to its end.
* **538 passed, 0 failed (0 gates), 0 skipped, 0 untested.** All 47 sections ended without an error. `SHA256SUMS.txt`:
  all 7,899 files match.
* **Section "5.31"** (4 checks) and **section "5.30"** (4 checks, their first run on your PC): all passed.
* **Thread limit (5.28):** passed (a bad value refused with its reason; a program inherits the limit; "all" gives 24 of 24).
* **GPU:**
  * OpenCL on the RTX 4060 Ti: the kernel compiled and 20,480 values were identical to the CPU;
  * CUDA (`validate_hardware.ps1`, CPU against CUDA bit for bit): exit 0, 0 GPU checks failed.

The exit status of the launcher was not sent. With every gate passed it should have been 0; that is inferred, not seen.

What it shows: the delivered 5.31 archive passes every check of 5.11 to 5.31 on your PC, the GPU included. It is not a
5.32 result: 5.32 has not run on your PC yet.
