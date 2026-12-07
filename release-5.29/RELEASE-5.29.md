# EightMax 5.29

5.29 succeeds 5.28 (build `ee17ef09049f0c67`). It is about three-way pots.

* **No program changes:** mwcli, the hosts and eqtime keep their 5.28 source. Only their build identifier differs.
* **Saved files keep their bytes and their trainer:** existing studies, fixtures, states, checkpoints and chart
  libraries. Nothing old is refused.
* **What you see does not change yet:** the 5.18 preflop charts stay first until your PC has run the three-way check.
* **What is new:** a measurement kit for your PC (item 7), a new chart model with one correction (item 8), and the rule
  that decides which library is shown first (item 9).

The rules were written before anything was measured (`plan-5.29.json`, in this folder and in `release-5.29/`).
**Amendment 1** was written after the plan's one-flop pipeline check and before any of the 256 real solves. It changes
the budget of each flop solve and nothing that decides (section 7).

## 0. Your 5.28 validation

`EightMax-5.28-results.zip`: 525 passed, 0 failed, 0 untested, every gate passed. The run used 12 of your 24
processors, the default limit (PC-RESULTS-CHECK-5.29.md). It is filed byte for byte in `release-5.28/pc-results/`.

## 7. Range-mean bias on eight three-way pots (item 7)

* **The question:** the preflop estimate splits a three-way pot among its players before any flop is solved. 5.26 found,
  in one pot, that it gives the small blind too much (mean share 0.309 against 0.233 solved). Is that error the same in
  other three-way pots?
* **The pots:** two per chart, from the shipped 5.18 charts six-max and eight-max at 25 and 40 bb. In each chart, the
  most frequent pot of two kinds:
  * the small blind calls an open and the big blind calls; the SB acts first after the flop;
  * a player in position calls an open and the big blind calls; the BB acts first.

| Pot | Chart | Caller | Set |
|---|---|---|---|
| 1 CO Raise 2, SB Call 1.5, BB Call 1 | 6-max 25 bb | SB | fit |
| 2 UTG Raise 2, BTN Call 2, BB Call 1 | 6-max 25 bb | in position | held-out |
| 3 HJ Raise 2.2, SB Call 1.7, BB Call 1.2 | 6-max 40 bb | SB | held-out |
| 4 UTG Raise 2.2, BTN Call 2.2, BB Call 1.2 | 6-max 40 bb | in position | fit |
| 5 MP Raise 2, SB Call 1.5, BB Call 1 | 8-max 25 bb | SB | held-out |
| 6 MP Raise 2, BTN Call 2, BB Call 1 | 8-max 25 bb | in position | fit |
| 7 HJ Raise 2.2, SB Call 1.7, BB Call 1.2 | 8-max 40 bb | SB | fit |
| 8 HJ Raise 2.2, BTN Call 2.2, BB Call 1.2 | 8-max 40 bb | in position | held-out |

* **How each pot is measured:** 32 flops, drawn by the plan's seed. The fit pots share no flop with the held-out pots.
  * Each flop is solved by the native multiway engine, the method of 5.26: 100 million sampled deals (amendment 1),
    with a saved half at 50 million.
  * The per-hand values of the first player to act after the flop are compared with the estimate.
* **The rule C7 (consistent):** the bias is CONSISTENT only if all of these hold:
  * at least 7 pots converged;
  * the pooled bias excludes 0;
  * at least 7 pots have the pooled bias's sign;
  * no pot lies clearly on the other side.
* **Where it runs:** 256 flop solves are 10 to 20 hours of work on your PC (`Run 5.29 three-way check on this PC.bat`,
  resumable). The development machine ran the plan's pipeline check: one flop a pot, at the plan's budget. That check is
  reported as such and is not a value of the rules (CONVERGENCE-5.29.md).
* **Amendment 1, and why:**
  * **What the pipeline check found:** in the three SB-caller pots, the small blind's share was still falling between 8
    and 16 million deals (by 0.9 to 1.3 points of the pot on their one flop).
  * **Why that matters:** averaging over flops does not remove a drift like that. The pots would probably have failed
    the plan's convergence rule because of the budget, not the bias.
  * **The change:** 100 million deals a flop, the budget 5.26 used. At 100 million, the two worst pots moved by 0.27 and
    0.58 points between the half and the full budget, under the plan's 1 point.
  * **Faster training:** each solve now uses per-deal action streams, so it trains on 2 threads (1.7 times as fast) and
    its result does not depend on the number of threads.
  * **What it does not change:** pots, flops, seeds, rules and thresholds.

## 8. One correction: chart model pf-5.29-3w-v1 (item 8)

* **The model:** the 5.18 preflop model with one parameter, `first3`. In a three-way pot that sees a flop, the share of
  the first player to act against each of the other two is lowered on the logit scale by `first3`. Heads-up pots are
  unchanged.
* **Proven (P29):** at first3 = 0 it is the 5.18 model. Its estimate is identical, and it rebuilds the shipped six- and
  eight-max 25 and 40 bb charts byte for byte.
* **Fitting and testing (only if C7 holds):**
  * **F8:** first3 is fitted on the four fit pots.
  * **H8:** it is then tested on the four held-out pots. It PASSES only if it brings the estimate closer to the solves
    there: the pooled improvement is above 0 with 95% confidence, and at least 3 of the 4 pots improve.
* **How the ranges change:** the kit writes, for six- and eight-max at 25 and 40 bb, the SB's response to every open and
  the BB's call behind an SB call, at first3 = 0 and at the fitted value (three-range-change.json, summary.txt).
* **No library of the model ships in 5.29.** If C7 holds, library 5.29 is solved from the λ your PC reports, in the
  release after your results return.

## 9. Which library is shown first (item 9)

* **The rule S9:** library 5.29 is shown first only if C7 is CONSISTENT and H8 PASSES. Library 5.18 then stays one click
  away, labelled.
* **Otherwise:** 5.18 stays first. If the SB-caller pots show a negative bias with a 95% interval below 0, the report
  says: *SB three-way calls in the 5.18 charts are too wide (the estimate gives the small blind more of a three-way pot
  than the solves do).*
* **Until your results return:** 5.18 is first, as in 5.28.

## Files

New:
* `tools/pf529.js`, `tools/pc529.js`, `tools/kit529/run.ps1`, `tools/kit529/flops.json`,
  `tools/validate_windows529.ps1`;
* `tests/v529.test.js`;
* "Run 5.29 three-way check on this PC.bat", "Run 5.11 to 5.29 validation.bat" and `launchers/make_script529.py`;
* `validation/5.29/`.

Changed:
* `web/lib_deep.js` (the model);
* `kit523/common.ps1` and `kit525/common.ps1` (accept 5.29);
* the version lists of the tests;
* `.github/workflows/windows.yml` (release tree).

Details are in BUILD-5.29.md.

No percentage of GTO is stated.
