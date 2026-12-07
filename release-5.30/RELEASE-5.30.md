# EightMax 5.30

5.30 succeeds 5.29 (build `56cd95a5373d0269`). It is about preflop values from a fixed set of flops.

* **No program changes:** mwcli, the hosts and eqtime keep their 5.29 source. Only their build identifier differs.
* **No interface change:** the page is built from the 5.29 web sources, byte for byte. No chart, chart model or library
  is added. The 5.18 preflop charts stay first.
* **Saved files keep their bytes and their trainer:** existing studies, fixtures, states, checkpoints and chart
  libraries. Nothing old is refused.
* **What is new:**
  * a fixed, weighted set of flops, `flopset-5.30-v1` (item 10);
  * the six-max 25 bb benchmark repeated on it, `set-5.30-v1` (item 11);
  * a written proposal for other pots (item 12).

The rules were written before anything was measured (`plan-5.30.json`, in this folder and in `release-5.30/`). The plan
has no amendment.

## 0. Your 5.29 validation

`EightMax-5.29-results.zip`: 530 passed, 0 failed, 0 untested, every gate passed. It ran on your PC with the GPU
sections executed (PC-RESULTS-CHECK-5.30.md). It is filed byte for byte in `release-5.29/pc-results/`.

The 5.29 three-way kit (`EightMax-5.29-pc-results.zip`) has not arrived. The verdicts of items 7 to 9 of 5.29 are still
open, and 5.30 ships that kit unchanged.

## 10. A fixed, weighted set of flops (flopset-5.30-v1)

* **Why:** fitting preflop values to 50 to 64 random flops failed in 5.19, 5.26 and 5.27, each time on flop noise.
* **The method:**
  * 64 flops are chosen to stand in for all 1,755 flop classes. Each flop carries the weight of the flops nearest to it.
  * The choice is a weighted k-medoids on each flop's exact equity profile against a random hand. It uses no solve.
  * Two independent sets are built from disjoint halves of the candidate flops. Neither may hold any of the 164 random
    flops of 5.26, which stay the reference.
* **The check, without solving anything:** how well each set reproduces the all-flop average of range against range
  equity by class at the benchmark pot. That equity is computed exactly: every turn, river and opponent combo, with card
  removal.
* **P10 (precondition): PASS.** The exact all-flop averages equal the preflop equity tables (largest difference
  1.97e-6).
* **S10 (the size rule): NOT MET.** The rule needed an error of at most 0.25 points on average and 1 point for any
  class. No size of 16 to 64 flops met it:
  * the best was 32 flops, with an average error of 0.72;
  * at 64 flops it was 1.26 and 1.35;
  * no set held a paired flop, and ace-high flops carried too much weight.

  By the rule, 64 flops were used.

## 11. The six-max 25 bb benchmark on the set: PASS

* **The pot:** BTN opens to 2 bb, BB calls, as in 5.26.
* **The solves:** each of the 128 flops of the two sets, by the flop solver of 5.19 unchanged.
* **The reference:** the 164 random flop solves of 5.26.
* **The outcome:** the rules of the plan gave these results.

| Rule | Result |
|---|---|
| P11: three reference flops solved again give the stored numbers | PASS (identical) |
| V11: each set nearer the reference than the 5.18 estimate (MSE 13.7 and 12.6 against 28.5 points²; bootstrap lower bounds 3.3 and 2.5 > 0) | PASS |
| A11: the two sets agree with each other (MSE 3.3) more closely than either agrees with the estimate (35.1, 38.0) | PASS |

**A caveat, found after the result (it decides nothing):** the two sets share most of their error. On exact equity
their errors correlate at 0.92. So A11, two sets of one rule agreeing, is weaker evidence than it looks. V11 carries
the result.

Measured against the reference flops outside each one, the fixed sets of 64 flops are 2 to 3 times nearer than the
random sets of 50 to 64 flops of 5.26. That is the flop noise this release set out to remove (CONVERGENCE-5.30.md).

## 12. Extension to other pots: proposed, not built

`EXTENSION-PROPOSAL-5.30.md` proposes the next steps:
* **which pots:** the eight most frequent heads-up pots of six-max 25 bb first;
* **the budget:** about 2,000 flop solves, about 10 to 19 hours on your PC, as a resumable launcher;
* **the chart:** a new chart model identifier, `pf-5.31-fs-v1`;
* **the gates:** six rules a new chart must pass before it is shown first;
* **a first step:** a stratified flop set that keeps paired flops.

Nothing of it is built, and no chart changes.

## Files

New:
* `tools/pf530.js`, `tools/kit530/flopset.json`, `tools/validate_windows530.ps1`;
* `tests/v530.test.js`;
* "Run 5.11 to 5.30 validation.bat" and `launchers/make_script530.py`;
* `validation/5.30/`;
* `EXTENSION-PROPOSAL-5.30.md`.

Changed:
* `kit523/common.ps1` and `kit525/common.ps1` (accept 5.30);
* the version lists of the tests;
* `.github/workflows/windows.yml` (release tree).

Details are in BUILD-5.30.md.

No percentage of GTO is stated.
