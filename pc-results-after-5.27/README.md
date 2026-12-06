# PC results after 5.27

Results from the user's PC (Windows 11, i7-13700F, 24 logical processors, 16 GB, RTX 4060 Ti), build
`d3f1902d4b844639`, copied here unchanged from the files the user sent. Only the upload prefixes were removed from the
file names.

| Folder | Launcher | Result |
|---|---|---|
| `5.27-validation/` | `Run 5.11 to 5.27 validation.bat` (2026-12-04, 3,205 s) | 520 passed, 0 failed, 0 skipped, 0 untested; GPU sections included |
| `5.26-three-way/` | `Run 5.26 preflop fit on this PC.bat` (2026-12-06, 192 min) | Item 10: HJ raise 2, SB call, BB call, six-max 25 bb, 24 flops, converged (half against full 0.0015). MAE3 0.1118 against 0.0770 for the heads-up estimate on the same number of flops: **WORSE THAN HEADS-UP**. SB mean share: estimate 0.3089, solved 0.2334 |
| `5.25-rbes-uniform/` | `Run 5.25 rbes uniform check.bat` (2026-12-06) | 20 seeds, 0 errors, bits reproduced on 5139, 5142, 5145. Ratio 0.685, 95% interval [0.448, 1.046]: **PART 2 NOT MET**; rbes-5.25-uniform is not offered |

The verdicts are those the tools printed, by the rules of `plan-5.26.json` and `plan-5.25.json`. Nothing here was
recomputed. No percentage of GTO is stated.
