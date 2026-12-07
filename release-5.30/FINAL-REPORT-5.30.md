# EightMax 5.30: final report

Build `87b7251e9c99653f`, version 5.30, on branch `ccr-41954eea-d8hzru`. The rules were written first:
`plan-5.30.json` was committed (`c3057c3`) before any equity was computed or any flop solved. The plan has no
amendment. No percentage of GTO is stated.

## What was decided

| Item | Rule | Result |
|---|---|---|
| 0: PC results after 5.29 | the validation script's own: every gate passes, none untested | **5.29 validation PASSED** on your PC: 530 passed, 0 failed, 0 untested, GPU sections run (PC-RESULTS-CHECK-5.30.md). The 5.29 three-way kit has not returned, so items 7 to 9 of 5.29 are still open |
| 10: the fixed set, P10 | the exact all-flop equity equals the preflop tables | **PASS** (1.97e-6, tolerance 2e-5) |
| 10: the fixed set, S10 | the smallest K at which both sets have E ≤ 0.25 and M ≤ 1.0 point | **NOT MET** at any of 16, 24, 32, 48 and 64 flops. Best: 32 flops, E 0.72 and 0.74. At 64: 1.26 and 1.35. K* = 64 by the rule |
| 11: P11 | three reference flops solved again give the stored numbers | **PASS**, identical |
| 11: V11 | both sets nearer the 164-flop reference than the 5.18 estimate, bootstrap lower bounds > 0 | **PASS**: MSE 13.7 and 12.6 against 28.5 points²; D 14.7 [3.3, 24.8] and 15.9 [2.5, 27.4] |
| 11: A11 | the two sets agree with each other more closely than either agrees with the estimate | **PASS**: 3.3 against 35.1 and 38.0 |
| 11 | PASS if V11 and A11 both pass | **PASS** |
| 12 | only if item 11 passes: a proposal, nothing built | **written:** EXTENSION-PROPOSAL-5.30.md. No chart changes; the 5.18 charts stay first |

## What this means

* **Item 11's question, answered for this one pot:**
  * Values from the weighted set are nearer a larger independent reference than the 5.18 estimate.
  * Two independent runs agree with each other more closely than either agrees with the estimate.
  * In mean absolute terms the gain is smaller: 2.9 and 2.8 points from the reference, against 3.6 for the estimate.
    Part of that distance is the reference's own noise: its two halves are 4.3 points apart.
* **The failure behind 5.19, 5.26 and 5.27 was flop noise.** Against held-out random flops, a fixed set of 64 flops is
  2 to 3 times nearer than a random set of 50 to 64 flops (CONVERGENCE-5.30.md). That is the noise this release set out
  to remove.
* **Item 10's own criterion failed.** No set reproduced the exact all-flop equities to the precision asked. A larger set
  did not help: 64 flops did worse than 32. The cause, seen after the result:
  * the method never picked a paired flop;
  * it put too much weight on ace-high flops;
  * offsuit aces came out worst.
* **The two sets share that bias.** Their errors correlate at 0.92 on exact equity. So A11 is weaker evidence than it
  looks; V11 carries the result. The proposal's first step targets this.

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* The exact flop equity code agrees with brute-force enumeration (2.2e-16). Its all-flop average is the preflop tables
  (P10).
* The k-medoids stops where no single swap helps. Rebuilt from the stored equities, it gives the shipped set bit for
  bit.
* The S10 numbers are exact, with no sampling.
* P11: the 5.30 code reproduces three stored 5.26 solves number for number.
* The item 11 numbers can be recomputed from the stored solves (regression suite).
* Nothing that existed changed (B0, VALIDATION-5.30.md):
  * the engine, the hosts, mwcli, eqtime and the page have no source change;
  * every chart model trains to the 5.29 bytes;
  * every chart library and the 5.29 kit keep their bytes.

**Tested on the development machine (Linux, 4 processors):**
* items 10 and 11 as above;
* the generality check on 8 pots (exact equity);
* the diagnostics after item 11.

The bootstrap intervals and the random-set comparisons carry sampling error. The rough split of the error rests on
assumptions stated in CONVERGENCE-5.30.md.

**Tested under Wine and on a hosted Windows runner:**
* the delivered archive;
* its validation launcher;
* the unchanged 5.29 kit, run quick on the 5.30 build inside the thread limit.

These results are in WINDOWS-CI-5.30.md, after delivery.

**Untested on your hardware:**
* all of 5.30;
* the 5.29 three-way measurement, which is still open.

**Untested anywhere:**
* fixed-set values on any pot other than the benchmark;
* eight-max, other stacks and three-way pots;
* any chart built from them.

## For you

* **Step 1:** run `Run 5.11 to 5.30 validation.bat`. Send back `EightMax-5.30-results.zip` and its exit status.
* **Still open:** `Run 5.29 three-way check on this PC.bat`, about 10 to 20 hours, resumable. Send back
  `EightMax-5.29-pc-results.zip`.
* **Your decision on item 12:** read EXTENSION-PROPOSAL-5.30.md. It recommends:
  * a stratified flop set first, on the development machine;
  * then a resumable PC launcher of about 2,000 flop solves, 10 to 19 hours, unmeasured on your PC.

  Nothing of it is built until you say so.
