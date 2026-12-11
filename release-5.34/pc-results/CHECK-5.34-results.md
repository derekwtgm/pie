# EightMax 5.34: your validation results, filed and checked

`EightMax-5.34-results.zip` is kept here byte for byte (SHA-256
`9cde7228621e7bf21e232484115aa7783e3fe527c974c83b192896e9038bd1d0`, 238,233 bytes, 17 files).

You also sent three files outside the zip:
* `Windows-validation-5.34.json` and `hardware-validation.json` are identical, byte for byte, to the copies in the zip
  (same SHA-256), so they are not stored twice.
* `device-results.json` is not in the zip. It is kept here as `device-results-5.34.json`, byte for byte (SHA-256
  `69daf06fa4b47cc967896660c49fff1853849e3ec060263769e1b9c135934a56`).

What the zip says, read from `Windows-validation-5.34.json`, `.txt` and `hardware-validation.json`:
* **Build** `93c7fae24fb09741`, version 5.34: the delivered 5.34 (the build of `EightMax-Windows-5.34.zip`, SHA-256
  bae9a3d5…2fe17). `SHA256SUMS.txt`: all 8,204 files match, so the files that ran are the delivered ones.
* **Machine:** physical Windows 11 Home (no Wine or virtual-machine indicator), 13th Gen Intel Core i7-13700F, 24 logical
  processors, 15.8 GiB, NVIDIA GeForce RTX 4060 Ti.
* **Full run** (not -Quick), 2026-12-10 18:45 to 19:45 local time (UTC−7 by the report), 3,583.5 s. The script ran to
  its end.
* **558 passed, 0 failed (0 gates), 0 skipped, 0 untested.** All 50 sections ended without an error.
* **Section "5.34"** (6 checks, their first run on your PC): all passed.
  * the chart-check kit matches its manifest (8 pots at R1's ranges, refset-5.34-v1, flopset-5.32-v1);
  * refset-5.34-v1 has 164 distinct flops, none of the 292 excluded;
  * **the lock**: while round 2 holds it the chart check refuses with exit 3 and names the holder; after release it
    runs;
  * **the busy check**: with a stand-in chart check running it refuses with exit 3 and names it; with the stand-in
    stopped it lets the caller go on; the validation launcher runs it;
  * the round-2 kit of 5.33, its runner, lock, busy check and the library of pf-5.31-fs-v1, byte for byte (17 files);
  * the release files.
* **Section "5.33"**: 7 of 7 passed again.
* **Thread limit (5.28):** passed. A bad value is refused with its reason, a program inherits the limit, and "all" gives
  24 of 24.
* **GPU:**
  * OpenCL on the RTX 4060 Ti: the kernel compiled and 20,480 values were identical to the CPU; the device self-test of
    5.17 passed 7 of 7, with the NashConv bits recorded on Linux.
  * CUDA (`validate_hardware.ps1`, CPU against CUDA bit for bit): exit 0 after 77 s, physical NVIDIA execution confirmed
    (`hardware-validation.json`: build 93c7fae24fb09741, `failures` empty, `passed` true).
  * CPU, Automatic, Hybrid and GPU-Preferred gave identical study measurements.
* **device-results.json:** build 93c7fae24fb09741. All four modes (CPU, Automatic, GPU, Hybrid) gave the same strategy,
  SHA-256 91786E3A…BEDE6: the same as your PC gave for 5.32 and 5.27, as expected, since the engine kept its bytes. On
  this small job Automatic chose the CPU without opening CUDA. GPU and Hybrid measured CUDA and chose the CPU as faster.

The exit status of the launcher was not sent. With every gate passed it should have been 0. That is inferred, not seen.

What it shows: the delivered 5.34 archive passes every check of 5.11 to 5.34 on your PC, the GPU, the lock and the busy
check included. The chart check is filed and checked in `CHECK-5.34-chart-check-results.md`.
