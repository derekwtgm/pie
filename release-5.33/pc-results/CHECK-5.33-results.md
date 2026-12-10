# EightMax 5.33: your validation results, filed and checked

`EightMax-5.33-results.zip` is kept here byte for byte (SHA-256
`2838c0903a1b292c30a1ff676101e1baf1df28c0581b5077523d970c100e4be9`, 236,674 bytes, 17 files). Nothing else was sent
with it.

What it says, read from `Windows-validation-5.33.json`, `.txt` and `hardware-validation.json` in the zip:
* **Build** `c120f595c7f7c533`, version 5.33: the delivered 5.33 (the build of `EightMax-Windows-5.33.zip`, SHA-256
  914bebef…978c0b). `SHA256SUMS.txt`: all 8,112 files match, so the files that ran are the delivered ones.
* **Machine:** physical Windows 11 Home (no Wine or virtual-machine indicator), 13th Gen Intel Core i7-13700F, 24 logical
  processors, 15.8 GiB, NVIDIA GeForce RTX 4060 Ti.
* **Full run** (not -Quick), 2026-12-10 02:15 to 02:50 local time, 2,130.5 s. The script ran to its end.
* **552 passed, 0 failed (0 gates), 0 skipped, 0 untested.** All 49 sections ended without an error.
* **Section "5.33"** (7 checks, their first run on your PC): all passed.
  * the library of pf-5.31-fs-v1 (its SHA-256, 8 pots, not shown first, on the page with the chart choice);
  * the other libraries unchanged, and no other library shipped;
  * the round-2 kit against its manifest;
  * **the lock**: with the 5.32 lock held, round 2 refused with exit 3 and named the holder; after release it ran;
  * **the busy check**: with a stand-in for the three-way test running it refused with exit 3 and named it; with the
    stand-in stopped it let the caller go on; the validation launcher runs it;
  * the Stage A and three-way kits of 5.32 byte for byte (20 files);
  * the release files.
* **Thread limit (5.28):** passed. A bad value is refused with its reason, a program inherits the limit, and "all" gives
  24 of 24.
* **GPU:**
  * OpenCL on the RTX 4060 Ti: the kernel compiled and 20,480 values were identical to the CPU.
  * CUDA (`validate_hardware.ps1`, CPU against CUDA bit for bit): exit 0 after 77 s, no failure, physical NVIDIA execution
    confirmed (`hardware-validation.json`: build c120f595c7f7c533, `failures` empty, `passed` true).
  * CPU, Automatic, Hybrid and GPU-Preferred gave identical study measurements.

The exit status of the launcher was not sent. With every gate passed it should have been 0. That is inferred, not seen.

What it shows: the delivered 5.33 archive passes every check of 5.11 to 5.33 on your PC, the GPU, the lock and the busy
check included. It is not a result of round 2: that launcher has not reported yet
(`EightMax-5.33-round2-results.zip`).
