# EightMax 5.28: final report

Build `ee17ef09049f0c67`, version 5.28, on branch `ccr-41954eea-d8hzru`. The rules were written first
(`plan-5.28.json`). No percentage of GTO is stated.

## What was decided, by rules written before

| Item | Rule | Result |
|---|---|---|
| 1 PC results after 5.27 | each by its own plan | 5.27 validation PASSED (520/0); 5.26 three-way WORSE THAN HEADS-UP; 5.25 uniform PART 2 NOT MET; each recomputed and the same as on your PC |
| 2 trainer for raked flops | trainer-rule-5.28-v1 (R2_auto, R2_default, R2_explicit, R2_kept) | implemented and tested; Automatic now chooses rbes for raked heads-up flop studies with Exact cards |
| 3 rake by pot type | G3a, G3b, R3_first | G3a PASS, G3b PASS; R3_first **PASS**: held-out 3-bet pot g = 1.855 [1.817, 1.897] inside [1.656, 2.056]; library 5.28 (cash-5.28-pt-v1) is shown first |
| 4 straddle | unchanged | cash-5.28-pt-v1 refuses a straddle; straddled charts train to the 5.27 bytes (B0) |
| 5 thread limit | default half, -Threads / EIGHTMAX_THREADS / threads.txt | implemented in every long launcher; same results with and without a limit (Linux) |
| 6 2.9 workflow | remove | removed |

## Proven, tested, untested

**Proven (exact, by construction or byte comparison):**
* cash-5.28-pt-v1 with every factor 2.4 is cash-5.20-v1: identical training bytes (G3a, B0 (i)).
* Every chart library of 5.27 is byte-identical in 5.28 (B0 (k)).
* The engine, the hosts and eqtime have no source change; training and checkpoints across 5.27 and 5.28 continue each
  other (B0).

**Tested on the development machine (Linux):**
* every chart of library 5.28 at packed exploitability ≤ 0.002 bb; one re-solved to the identical pack;
* the H3 measurement (16 flops, all converged under 0.5% of the pot);
* the trainer rule against every excluded condition and against 5.27's choices;
* a page-made raked flop rbes spec trains in mwcli, and its state imports into the page;
* the Library choice and the straddled custom chart in Chromium;
* the 5.27 kit with and without a thread limit.

The full lists are in VALIDATION-5.28.md.

**Tested under Wine and on a hosted Windows runner (after delivery, WINDOWS-CI-5.28.md):**
* the delivered archive and its validation launcher;
* the quick 5.27 kit with `-Threads 2`, where every child process must run on 2 processors.

**Untested on your hardware:** all of 5.28. In particular:
* whether the default thread limit (12 of 24) stops the restarts your PC had under full load;
* rbes chosen automatically for page-made raked flop studies on your PC (the measurement used tool-made specs of the
  same engine);
* the per-type factors outside what was measured: 3-bet pots at 150 to 250 bb and at 8 seats, squeezed 3-bet pots,
  other rakes, limped pots, and 4-bet pots.

## For you

* **Run:** `Run 5.11 to 5.28 validation.bat` and send back `EightMax-5.28-results.zip` with its exit status. Nothing
  else needs your PC in 5.28.
* **If your PC restarts again:** put a smaller number in `threads.txt` (for example 8).
* **Next release:** 5.29, three-way pots, when you say "continue". The 5.26 three-way result points the same way as the
  question of 5.29 item 7: the estimate's small blind is too strong three-way (mean share 0.309 against 0.233 solved).
