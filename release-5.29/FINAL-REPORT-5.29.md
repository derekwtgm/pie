# EightMax 5.29: final report

Build `56cd95a5373d0269`, version 5.29, on branch `ccr-41954eea-d8hzru`. The rules were written first (`plan-5.29.json`,
committed before any flop of the eight pots was solved). Amendment 1 was written after the plan's one-flop pipeline check
and before any of the 256 real solves; it changes the budget a flop and no rule. No percentage of GTO is stated.

## What was decided, and what waits for your PC

| Item | Rule | Result |
|---|---|---|
| 0 PC results after 5.28 | the validation script's own (every gate passes, none untested) | 5.28 validation **PASSED** on your PC: 525 passed, 0 failed, 0 untested, 12 of 24 processors (PC-RESULTS-CHECK-5.29.md) |
| 7 range-mean bias on eight three-way pots | three-5.29-v1; C7 (consistency) | **waits for your PC.** The kit is built and checked. The development machine ran the pipeline check of the plan: one flop a pot at the plan's budget. Its report is NO VERDICT, as the plan requires for one flop a pot (CONVERGENCE-5.29.md) |
| 7 amendment 1 | written after the pipeline check, before any real solve | the SB-caller pots were still drifting at 16M deals (1.01, 1.07, 1.51 points between 8M and 16M on their one flop), so the budget becomes 100M deals a flop (the 5.26 budget), with per-deal action streams so that a solve trains on its threads. At 100M the two worst pots moved 0.27 and 0.58 points between 50M and 100M. No rule, threshold, pot, flop or seed changes |
| 8 one correction, fitted and held out | P29, then F8 and H8 only if C7 is CONSISTENT | P29 **PASS** on the four charts (proven on this machine and recomputed by the kit on your PC). F8 and H8 wait for your PC: the kit computes them only if C7 holds |
| 8 new chart model | pf-5.29-3w-v1, its own identifier | implemented: the 5.18 model with one parameter `first3`. At first3 = 0 it rebuilds the shipped 25 and 40 bb charts byte for byte. No library of it ships yet |
| 9 which library is shown first | S9 | **5.18 stays first** until the PC result returns. If C7 and H8 pass on your PC, library 5.29 is built from the λ your PC reports in the next release and shown first. Otherwise 5.18 stays first, and the report says whether SB three-way calls in the 5.18 charts are too wide |

## Proven, tested, untested

**Proven (exact, by construction or byte comparison, on this machine):**
* pf-5.29-3w-v1 at first3 = 0 is the 5.18 model (P29):
  * (a) estShare3 is identical at every three-way pot of the four charts (largest difference 0);
  * (b) at first3 = 0.5 the three-way values used in training equal those of estShare3, to at most 1e-12;
  * (c) the six- and eight-max 25 and 40 bb charts, solved as `tools/gen_deep.js`, are the shipped 5.18 data strings,
    byte for byte.
* Every chart library of 5.28 is byte-identical in 5.29 (B0 (k)). No library 5.29 exists in the build.
* The engine, the hosts, mwcli and eqtime have no source change. Training and checkpoints across 5.28 and 5.29 continue
  each other (B0).

**Tested on the development machine (Linux):**
* the eight pots of the plan are found in the shipped charts, with the plan's texts;
* the 64 flops of the plan are redrawn identically;
* the kit's specs train in mwcli and give per-hand values;
* the whole pipeline ran end to end at the plan's budget, one flop a pot (CONVERGENCE-5.29.md): timings, memory and the
  half-to-full convergence of that flop;
* for amendment 1, on the same flops:
  * pots 1 and 7 at 32M and at 100M deals;
  * pot 7 with per-deal against shared action streams at 16M (equivalent: 0.33 points apart, the same drift);
  * per-deal streams give the same state on 1, 2 and 3 threads, and 2 threads train 1.7 times as fast;
* the decision path on synthetic data:
  * a planted correction λ = 0.3 is recovered (|λ̂ − 0.3| < 0.05), and H8 and S9 pass;
  * with no bias, C7 says NOT CONSISTENT;
  * with an SB-only bias, 5.18 stays first and the "too wide" sentence is printed;
  * an incomplete run gives NO VERDICT;
* the kit is resumable: a finished flop is not solved again, and states are deleted after their values are taken.

The full lists are in VALIDATION-5.29.md.

**Tested under Wine and on a hosted Windows runner (after delivery, WINDOWS-CI-5.29.md):**
* the delivered archive and its validation launcher;
* the quick 5.29 kit with `-Threads 2`, where every child process must run on 2 processors.

**Untested on your hardware:** all of 5.29. In particular:
* the three-way measurement itself: 256 flop solves that only your PC runs;
* the runtime and memory of 6 solves at a time, 2 threads each, on your i7-13700F (estimated at 10 to 20 hours from
  your 5.26 three-way run);
* whether the thread limit holds your PC steady for 10 to 20 hours of load: the validation run of 5.28 was not that
  long, and the kit may be stopped and resumed at any time;
* whether 100M deals bring every pot under the plan's convergence rule over 32 flops. Pots 1 and 7 were checked on one
  flop each. Pot 7 had the largest difference at 16M; pot 3 lay between pots 1 and 7, and the other five lay below.

**Untested anywhere (from the plan):**
* the values of the seats that act second and last in a three-way pot: the engine gives per-hand values only for the
  seat that acts at a node, so only the first seat to act is measured;
* stacks other than 25 and 40 bb; four-way pots; ICM; exact cards (Ranked hand groups are used, as in 5.26).

## What the 5.26 result already says (information, not a verdict of 5.29)

5.26 item 10 on your PC: in HJ open, SB call, BB call (six-max 25 bb), the estimate gave the small blind a mean share of
0.309 of the three-way pot against 0.233 solved. That is one pot. The plan of 5.29 asks whether eight other pots point
the same way, by a rule written before any of them was solved.

## For you

* **Step 1:** run `Run 5.11 to 5.29 validation.bat`. Send back `EightMax-5.29-results.zip` and its exit status.
* **Step 2:** run `Run 5.29 three-way check on this PC.bat`.
  * It takes about 10 to 20 hours at the default thread limit. You can stop it and resume it at any time.
  * Send back `EightMax-5.29-pc-results.zip` and the exit status it prints.
* **If your PC restarts:** run the launcher again. A smaller number in `threads.txt` (for example 8) lowers the load.
* **Next release:** 5.30, preflop values from a fixed flop set, when you say "continue". The 5.29 verdicts are checked
  from your raw files at the start of 5.30.
