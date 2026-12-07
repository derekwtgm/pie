# EightMax 5.28 item 1: the three PC results after 5.27, checked against their own rules

The input is the folder `pc-results-after-5.27` you sent: build `d3f1902d4b844639` (5.27) on your PC (Windows 11,
i7-13700F, 24 logical processors, 16 GB, RTX 4060 Ti). Each verdict was recomputed on the development machine from its
raw files, with the tools of its own release, by the rule of its own plan (plan-5.28.json item1_pc_results, written
before the check).

| Result | Rule | Recomputed | Verdict | Filed in |
|---|---|---|---|---|
| "Run 5.11 to 5.27 validation.bat" | the validation script's own gates | 520 passed, 0 failed, 0 skipped, 0 untested; gateFailed 0; allGatesPassed true; GPU sections included | **PASSED** | `release-5.27/pc-results/validation-5.27/` |
| 5.26 item 10, three-way pot (HJ raise 2, SB call, BB call, six-max 25 bb, 24 flops) | plan-5.26.json item10_threeway, amendment 2 | `tools/pf526.js three-report` of 5.26 on your raw per-hand files: identical to the report your PC wrote. Half against full 0.0015 (converged). MAE3 0.1118 against 0.0770 for the heads-up estimate on the same number of flops | **WORSE THAN HEADS-UP** | `release-5.26/pc-results/` |
| 5.25 item 2 part 2, rbes-5.25-uniform | plan-5.25.json item 2 | from `summary.txt` and `raw.jsonl` (t quantile 2.093, 19 degrees of freedom): paired geometric-mean ratio 0.685, 95% interval [0.448, 1.046]; the bits of seeds 5139, 5142 and 5145 equal the development machine's | **PART 2 NOT MET** | `release-5.25/your-pc/rbes-uniform/` |

## Notes

* **5.26 item 10:** the chart your PC solved matches the development machine's chart except for timing fields and the
  last digit of one floating-point sum. In the three-way pot the estimate gives the small blind a mean share of 0.309
  of the pot, and the solves give 0.233. This is the same direction as 5.29 item 7 will measure on more pots: the
  estimate's small blind is too strong three-way.
* **5.25:** the point estimate favours the candidate, but the interval reaches above 1, so the rule keeps
  rbes-5.10-v1 unchanged. rbes-5.25-uniform is not offered.
* **What changes in 5.28:** nothing. Each verdict is the one its tool printed on your PC.

The files are kept byte for byte. The README you sent is `release-5.28/pc-results-after-5.27-README.md`.

No percentage of GTO is stated.
