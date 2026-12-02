# EightMax 5.22 on your PC

Windows 11 Home, i7-13700F (24 logical processors), 15.8 GiB, RTX 4060 Ti; build `f238e05a4e03243f`. The files you
sent are in `your-pc/`.

## Step 1, run again after allowing `mwcli.exe`: **502 passed, 0 failed, 0 skipped, 0 untested**

`your-pc/validation-rerun/` (started 2026-12-02 08:21 -07:00, 1,304 s, physical Windows). Defender had reported
`mwcli.exe` as `Trojan:Win32/Wacatac.C!ml`, a machine-learning detection with no named signature. The 5.22 file
imports the same 230 functions from the same three libraries (kernel32, msvcrt, bcrypt) as the 5.21 file, and it is
reproduced byte for byte by a second build. Before the rerun, one Defender exclusion was added for that file only,
after its SHA-256 was checked against `d3f9f5b0...14ed`.

* `mwcli.exe` and `EightMax.exe` name build `f238e05a4e03243f`; the fourteen self-tests: every check passed (5.17:
  13, its OpenCL checks included).
* Section "5.22": **7 of 7**: the name table; UTG, HJ, CO, BTN, SB, BB in `mwcli.exe`'s report; the trainer rule; the
  rbes and default states equal to Linux; the frozen rbes batch with 1 and 24 threads; the identifiers (rbes
  `ecbe5cecfb9fd704` equal to the page, default `45d260a84136ed68` equal to 5.21); L1 12 of 12.
* GPU: the RTX 4060 Ti ran CUDA bit for bit against the CPU (0 GPU checks failed) and the OpenCL exact best response
  (G1 passed; 20,480 values identical to the CPU).
* The overall exit status printed by the launcher was not sent; the report has 0 failed and 0 untested.

## Step 1, first run: not a valid result

`your-pc/validation/Windows-validation-5.22.txt`: 44 passed, 103 failed (83 gate), 2 skipped, 36 untested.

* **One cause.** Windows refused to start `mwcli.exe`: "Operation did not complete successfully because the file
  contains a virus or potentially unwanted software" (55 checks). Later checks report "The system cannot find the file
  specified": the file had been removed or quarantined. Every failed and untested check needs `mwcli.exe`; **none
  failed on a wrong result.**
* What ran passed: `EightMax.exe` (build id, desktop host, refused study, the 5.12/5.20 library served, the raked
  heads-up spot, the 5.21 fixes A1-A3 and `/api/check64`, the 5.22 identifiers), `eqtime.exe` (the 5.14 quick
  trials; item 2 L1 12 of 12), `gpustress.exe`, and the interface checks (the 5.22 name table and trainer rule).
* 5.21's `mwcli.exe` ran on this PC (495 passed, 0 failed). The detection is new with the 5.22 file; its name is not
  in the report.
* **Untested on your PC:** everything that needs `mwcli.exe` (the self-tests, the golden states, every state
  reproduction, items 1 and 3 through `mwcli.exe`, the GPU sections). To be run again once the file is allowed:
  extract again, check `mwcli.exe` SHA-256 `d3f9f5b0d6d2e6f6060e88be17983bd3cbec481d76a66d77e66b3a5e013f14ed`, allow
  that one detection, run the launcher.

## Step 2: `Run 5.22 rbes long comparison.bat`: the rule HOLDS

`your-pc/rbes-long-results/`: 492 rows, 0 errors; the run was resumed once (240 units, then the 66 missing).
L1 12 of 12 identical: PASSED. 20 of 20 valid seeds for every game and budget; no run of either trainer reached the
table limit; every run trained its full budget.

The table below was recomputed from `raw.jsonl` independently of `eqtime.exe` (geometric mean of NashConv(rbes) /
NashConv(default) over 20 paired seeds; Student-t on the ln-ratio; Bonferroni over 12 intervals). It equals
`summary.txt`.

| game | 64 s | 256 s |
|---|---|---|
| rg-hu-river | 0.642 [0.582, 0.708] better | 0.666 [0.569, 0.781] better |
| rg-river3 | 0.621 [0.407, 0.949] better | 0.776 [0.582, 1.035] unresolved |
| rg-hu-turn | 0.715 [0.653, 0.783] better | 0.709 [0.671, 0.750] better |
| rg-turn3 | 0.814 [0.761, 0.870] better | 0.796 [0.743, 0.852] better |
| rg-turn4 | 0.941 [0.728, 1.216] unresolved | 0.990 [0.743, 1.320] unresolved |
| rg-icm3-river | 0.388 [0.283, 0.532] better | 0.301 [0.210, 0.432] better |

* 64 s: better 5, unresolved 1, worse 0: **HOLDS**. 256 s: better 4, unresolved 2, worse 0: **HOLDS**.
* **Withdrawal rule W: not triggered.** Automatic keeps choosing rbes as released.
* Information, no verdict: on rg-turn4 the ratio rises with the budget (1 s 0.567, 4 s 0.667, 16 s 0.888, 64 s 0.941,
  256 s 0.990), and on rg-river3 (0.445, 0.480, 0.463, 0.621, 0.776). On these two games the lead of rbes looks like a
  head start that shrinks with longer budgets; on the other four it does not.

No percentage of GTO follows from any of this: the games are small reference games with exact evaluation.
