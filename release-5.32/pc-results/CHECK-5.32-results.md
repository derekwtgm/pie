# EightMax 5.32: your validation results, filed and checked

`EightMax-5.32-results.zip` is kept here byte for byte (SHA-256
`36d50cbf97c2c787a20919922397590eb9bfa4fa54e11e2c6fcc30fd95da394a`, 235,785 bytes, 17 files).

You also sent four files outside the zip:
* `hardware-validation.json`, `Windows-validation-5.32.json` and `Windows-validation-5.32.txt` are identical, byte for byte, to the
  copies in the zip (same SHA-256), so they are not stored twice.
* `device-results.json` is not in the zip. It is kept here as `device-results-5.32.json`, byte for byte (SHA-256
  `815a0f05046708d9f55180c0c43ee8b2b1159a517720232a42538b50bc8018f4`).

What it says, read from `Windows-validation-5.32.json` and `.txt` in the zip:
* **Build** `a1b8c70b51535672`, version 5.32: the delivered 5.32 (the build of `EightMax-Windows-5.32.zip`, SHA-256 c2d3deff…).
* **Machine:** physical Windows 11 Home (no Wine or virtual-machine indicator), 13th Gen Intel Core i7-13700F, 24 logical
  processors, 15.8 GiB, NVIDIA GeForce RTX 4060 Ti.
* **Full run** (not -Quick), 2026-12-08 19:06 to 19:34 local time, 1,667.6 s. The script ran to its end.
* **545 passed, 0 failed (0 gates), 0 skipped, 0 untested.** All 48 sections ended without an error. `SHA256SUMS.txt`:
  all 8,005 files match.
* **Section "5.32"** (7 checks, their first run on your PC): all passed. These cover flopset-5.32-v1 (15 strata, each at its
  raw weight), the Stage A kit and the three-way test kit against their manifests, the lock between the two launchers (a second
  holder refused with exit 3), no chart from 5.32, and the earlier sets and kits unchanged.
* **Thread limit (5.28):** passed. A bad value is refused with its reason, a program inherits the limit, and "all" gives 24 of 24.
* **GPU:**
  * OpenCL on the RTX 4060 Ti: the kernel compiled and 20,480 values were identical to the CPU.
  * CUDA (`validate_hardware.ps1`, CPU against CUDA bit for bit): exit 0 after 78 s, 0 GPU checks failed, physical NVIDIA
    execution confirmed.
  * CPU, Automatic, Hybrid and GPU-Preferred gave identical study measurements.
* **device-results.json:** build a1b8c70b51535672. All four modes (CPU, Automatic, GPU, Hybrid) gave the same strategy, SHA-256
  91786E3A…BEDE6. That is the same strategy your PC gave for 5.27 (`release-5.27/pc-results/validation-5.27/device-results.json`).
  This is expected, because the engine kept its bytes. On this small job, Automatic chose the CPU without opening CUDA. GPU and
  Hybrid measured CUDA and chose the CPU as faster.

The exit status of the launcher was not sent. With every gate passed it should have been 0. That is inferred, not seen.

What it shows: the delivered 5.32 archive passes every check of 5.11 to 5.32 on your PC, the GPU included. It is not a result
of Stage A or of the three-way test. Those two launchers have not reported yet (`EightMax-5.32-stageA-results.zip` and
`EightMax-5.32-threeway-results.zip`).
