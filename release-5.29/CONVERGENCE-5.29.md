# EightMax 5.29: measurements and decisions

All rules are in `plan-5.29.json`. It was committed to the development branch (commit `4e7ca9e`) before any flop of the
eight pots was solved. Amendment 1 (commit `14e2b98`) was written after the plan's one-flop pipeline check and before
any of the 256 real solves: it changes the budget a flop and the action streams, and no rule. Proven, tested and
untested are kept apart. No percentage of GTO is stated.

**Where the verdicts come from:** the verdicts of items 7 to 9 (C7, F8, H8, S9) are computed on your PC by
`Run 5.29 three-way check on this PC.bat`. This report holds:
* the method;
* the proofs that do not need solves (P29);
* the pipeline check of the development machine (one flop a pot, which the rules refuse to judge);
* amendment 1 and the measurements behind it;
* the tests of the decision code on synthetic values.

## Item 7: the range-mean bias on eight three-way pots (method three-5.29-v1)

### What is measured

The preflop estimate (the 5.18 model, `estShare3`) gives each player of a three-way pot a share of the pot before any
flop is solved. For the first player to act after the flop, F, the kit compares that share with the share the solved
flops give. Per hand class k, at the ranges of the shipped 5.18 chart:

* **S_p(k):** the mean of the per-hand values of class k over every hand of k on every flop of the pot's set, divided by
  the pot;
* **E_p(k):** the estimate's share for class k against the reach of the other two (as 5.26);
* **weights:** w_k = π(k) · reach_F(k), over the classes with reach_F(k) ≥ 0.001;
* **bias:** B_p = Σ w_k (S_p(k) − E_p(k)) / Σ w_k. Negative means the estimate is too high.

### The pots (selection rule of the plan; `tools/pf529.js prep` refuses to start if a key or text differs)

| Pot | Chart | Line | Caller | First to act | Set |
|---|---|---|---|---|---|
| 1 | 6-max 25 bb | CO Raise 2, SB Call 1.5, BB Call 1 | SB | SB | fit |
| 2 | 6-max 25 bb | UTG Raise 2, BTN Call 2, BB Call 1 | in position | BB | held-out |
| 3 | 6-max 40 bb | HJ Raise 2.2, SB Call 1.7, BB Call 1.2 | SB | SB | held-out |
| 4 | 6-max 40 bb | UTG Raise 2.2, BTN Call 2.2, BB Call 1.2 | in position | BB | fit |
| 5 | 8-max 25 bb | MP Raise 2, SB Call 1.5, BB Call 1 | SB | SB | held-out |
| 6 | 8-max 25 bb | MP Raise 2, BTN Call 2, BB Call 1 | in position | BB | fit |
| 7 | 8-max 40 bb | HJ Raise 2.2, SB Call 1.7, BB Call 1.2 | SB | SB | fit |
| 8 | 8-max 40 bb | HJ Raise 2.2, BTN Call 2.2, BB Call 1.2 | in position | BB | held-out |

The split is a half fraction of the 2 × 2 × 2 design (seats, stack, caller): each set holds every level of every factor
twice.

### The flops

* **The draw:** 64 distinct flops of the 1,755, drawn in proportion to their weight without replacement
  (Efraimidis–Spirakis, mulberry32 seed 5290001), in draw order.
* **The sets:** set F (draws 1 to 32) for the fit pots and set H (draws 33 to 64) for the held-out pots. They share no
  flop.
* **The file:** `tools/kit529/flops.json`. v529 redraws the flops and compares them with it.

### The solves (as 5.26 item 10; budget and streams by amendment 1)

* **Engine:** native multiway engine, external sampling, Ranked hand groups, 32 deals per update, per-deal action
  streams (amendment 1; the plan as written had shared streams).
* **Tree:** flop 33%, turn and river 75%, raises allowed, at most 2 bets a street.
* **Ranges:** reach at least 0.001; weights max(0.01, reach).
* **Budget:** 100 million sampled deals, with a saved half at 50 million (amendment 1; the plan as written had 16 million
  and 8 million).
* **Values:** the per-hand values of F, from 1,000 samples (mwcli `--ev`).

A pot is CONVERGED if the w-weighted mean absolute difference between S_p at the half and at the full budget (50M and
100M) is below 0.01 of the pot (the rule of 5.26).

### The rule C7 (written before)

**CONSISTENT** if all of these hold:
* (a) at least 7 of the 8 pots are converged;
* (b) the pooled bias (the mean of B_p) has a 95% interval that excludes 0;
* (c) at least 7 converged pots have a B_p with the sign of the pooled bias (all of them if only 7 converged);
* (d) no converged pot's 95% interval lies entirely on the other side of 0.

Otherwise **NOT CONSISTENT**, and item 8 stops.

**Intervals:** percentile intervals from 2,000 resamples of the 32 flops of each set (seed 5290002). Every pot of a set
uses the same resampled flop indices.

## Pipeline check on the development machine (not a value of the rules)

The plan has the development machine solve one flop a pot at the full budget of the plan as written (16M deals, the
half at 8M; shared action streams, one thread a solve), to check the pipeline. It is reported as such: one flop a pot
decides nothing, and the report says NO VERDICT.

* **Where it ran:** `/work/p529/pipe`, with the 5.29 tools and the Linux `mwcli` (the engine has no source change in
  5.29). Each pot ran on the first flop of its set, three threads for the values, one solve at a time.
* **The files:** `validation/5.29/pipeline/`: the specs, meta and values of every pot, the log, `three-report-5.29.json`
  and `summary.txt`. The training states were deleted after their values were taken, as the kit does.

| Pot | First to act | Hands of F | Rows at 16M | Training to 8M (s) | 8M to 16M (s) | Values, both budgets (s) | Flop total (min) | Peak memory (MiB) | 8M vs 16M (points) | Solved share | Estimate | Difference (points) |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 (fit) | SB | 96 | 4,062,182 | 211 | 190 | 39 | 7.3 | 562 | 1.01 | 36.80 | 30.92 | 5.88 |
| 2 (held-out) | BB | 270 | 1,921,271 | 152 | 151 | 81 | 6.4 | 285 | 0.37 | 21.41 | 18.23 | 3.17 |
| 3 (held-out) | SB | 141 | 2,675,481 | 195 | 216 | 52 | 7.7 | 420 | 1.07 | 32.08 | 31.36 | 0.71 |
| 4 (fit) | BB | 208 | 3,935,528 | 207 | 227 | 87 | 8.7 | 555 | 0.98 | 33.14 | 24.54 | 8.60 |
| 5 (held-out) | SB | 138 | 2,367,847 | 186 | 179 | 48 | 6.9 | 395 | 0.59 | 29.76 | 30.80 | -1.04 |
| 6 (fit) | BB | 339 | 3,059,681 | 158 | 163 | 118 | 7.3 | 455 | 0.55 | 27.48 | 17.90 | 9.58 |
| 7 (fit) | SB | 149 | 4,705,642 | 199 | 214 | 65 | 8.0 | 723 | 1.51 | 34.60 | 31.09 | 3.50 |
| 8 (held-out) | BB | 238 | 2,597,221 | 177 | 196 | 81 | 7.6 | 411 | 0.74 | 27.33 | 24.43 | 2.89 |

**Reading the table:**
* "Solved share", "Estimate" and "Difference" are percent of the pot for the first seat to act, on ONE flop.
  * A pot's share moves by about 11 points from flop to flop (5.26), so one flop says nothing about the bias.
  * They are shown because the report computed them, not as a value of the rules.
* **What the check shows:**
  * the pipeline works end to end for every pot;
  * a flop takes 6.4 to 8.7 minutes on one processor here (mean 449 s);
  * a solve peaks at 285 to 723 MiB.
* **The report** (`tools/pf529.js report`): C7 "NO VERDICT: a check with 1 flop(s) a pot (the plan has 32)", S9 "NO
  VERDICT", P29 PASS (below).

**What it found that matters:** in the three SB-caller pots 1, 3 and 7, the 8M-vs-16M difference of their one flop is
above the plan's 1 point: 1.01, 1.07 and 1.51.
* **It is a drift, not noise:** the first seat's range-mean share was still falling, by 0.87, 0.93 and 1.32 points from
  8M to 16M. A drift in one direction does not average out over flops (`validation/5.29/amendment1/convnoise.js`).
* **Evidence from 5.26:** averaging 24 flops only halved the per-flop difference on your PC's raw files.
* **The consequence:** at 16M, rule (a) of C7 (at least 7 of 8 pots converged) would probably fail because of the budget
  and not because of the bias, and the measured SB shares would be too high. This led to amendment 1 (next section).

## Amendment 1: 100 million deals a flop, per-deal action streams

* **When:** written after the pipeline check above and before any of the 256 real solves, then committed (`14e2b98`).
  No rule of the plan had been applied to any value.
* **What was seen first:** the full disclosure is in `plan-5.29.json`: the pipeline table above, including the one-flop
  differences between the solves and the estimate.
* **The measurements behind it:** on the same flops as the pipeline check, development machine
  (`validation/5.29/amendment1/`):

| Run | Pot 1 (CO open, SB and BB call, 6-max 25 bb) | Pot 7 (HJ open, SB and BB call, 8-max 40 bb) |
|---|---|---|
| shared streams, 1 thread: 8M vs 16M (the pipeline check) | 1.01 points (drift −0.87) | 1.51 points (drift −1.32) |
| shared streams, 1 thread: 16M vs 32M | 0.65 points (drift −0.52) | 1.16 points (drift −0.95) |
| per-deal streams, 2 threads: 50M vs 100M | **0.27 points** (drift −0.21) | **0.58 points** (drift −0.43) |
| range-mean share of the SB at 8M, 16M, 32M; 50M, 100M | 37.67, 36.80, 36.27; 36.07, 35.86 | 35.92, 34.60, 33.64; 33.15, 32.72 |
| 16M trained straight through against 8M + 8M continued | identical values | identical values |
| per-deal against shared streams at 16M | | 0.33 points apart (range means 34.50 and 34.60; the same 8M-vs-16M drift, 1.51 points) |
| time a flop, 100M at 2 threads, 2 solves at a time on 4 processors | 25.7 min | 30.8 min |
| peak memory at 100M (training) | 843 MiB | 944 MiB |

* **Per-deal action streams:** they make a solve's training use its threads.
  * The state is the same for 1, 2 and 3 threads (pot 7 at 2M deals; the 1- and 3-thread case is also in `v529`).
  * 2 threads train 1.7 times as fast as one here (27.7 s against 48.0 s for 2M deals; 126 s against 214 s for 8M).
* **The budget:** 100M deals is the budget of 5.26 item 10. Its SB-caller pot converged at 0.15 points over 24 flops on
  your PC.
* **The runtime estimate of the kit:** it starts from your PC's 5.26 three-way solves (100M deals and the values of a
  flop in about 24 minutes on one thread, three at a time).
  * With 2 threads a solve and 6 at a time, that gives 256 × 24 min / 1.7 / 6 ≈ 10 hours.
  * The kit prints "about 10 to 20 hours", allowing twice that, and then a measured estimate after every flop.
  * At the speed of the development machine it would take about twice as long.
* **Unchanged:** the pots, the split, the flops and their seeds, the value samples and their seed, every statistic, rule
  and threshold, the thread limit, J and the threads a solve, and the identifiers.

## Item 8: chart model pf-5.29-3w-v1 and the precondition P29

### The model

`web/lib_deep.js`, `cfg.model = 'pf-5.29-3w-v1'`, one parameter `cfg.first3 = λ` (a number in [−3, 3], required).

* **The correction:** in a three-way pot that sees a flop, let F be the first player to act after the flop. Every
  pairwise share of F against another player has its logit lowered by λ. The share of that player against F rises by
  the same amount, so the two still add up to one.
* **Everything else** is the 5.18 model: at most 3 players, the 5.18 cold-call rule, heads-up pots unchanged.
* **Refusals:**
  * ICM is refused: the correction was measured in chip pots;
  * `first3` is refused without the model;
  * an unknown model is refused with a message that names the four models this program knows.

### P29 (the precondition; any failure stops item 8)

| Check | Rule | Result (development machine; the kit recomputes it on your PC) |
|---|---|---|
| (a) | estShare3 at first3 = 0 equals the 5.18 model at every three-way pot of the four charts, at most 1e-15 | largest difference **0** over 170 three-way pots (reached, no all-in) |
| (b) | at first3 = 0.5 the values the model trains with equal its estShare3 at every three-way pot of the four charts, at most 1e-12 | largest difference **3.8e-15** over 214 three-way pots (300 iterations) |
| (c) | at first3 = 0 the six- and eight-max 25 and 40 bb charts, solved as `tools/gen_deep.js`, are the shipped 5.18 data strings | **identical**, all four (725, 1,075, 675 and 1,325 iterations) |

**P29: PASS.** B0 (i) also trains pf-5.29-3w-v1 at first3 = 0 against the 5.18 model of 5.28: identical dumps at 6
seats 25 bb and 8 seats 40 bb, 400 iterations.

### F8 and H8 (on your PC, only if C7 is CONSISTENT)

* **F8:** λ̂ minimises the sum of MSE_p(λ) over the four fit pots: a grid of step 0.01 on [−3, 3], then golden-section
  search to 1e-6. A minimum on the boundary is reported as AT THE BOUNDARY, and H8 is still applied.
  * Information: the 95% interval of λ̂ (2,000 resamples of set F, seed 5290004), and B_p before and after on each fit
    pot.
* **H8:** on each held-out pot, D_q = MSE_q(0) − MSE_q(λ̂).
  * **PASS** if the lower bound of the pooled D (2,000 resamples of set H, seed 5290003) is above 0, AND D_q > 0 on at
    least 3 of the 4 held-out pots (on every converged one if only 3 converged).
* **The range change:** whether H8 passes or not, the kit writes the charts at first3 = 0 and at λ̂, six- and eight-max
  at 25 and 40 bb:
  * the SB's response to every open;
  * the BB's call behind an open and an SB call;
  * the SB's call by class against the most frequent opener.

### The decision code, tested on synthetic values (v529; they test the code, never the outcome)

The per-hand values were generated from pf-5.29-3w-v1 at a known λ for every pot, with a per-flop shift (sd 0.02 of
the pot) and per-hand noise (sd 0.05). Then `tools/pf529.js report` ran on them:

| Planted | C7 | F8 | H8 | S9 |
|---|---|---|---|---|
| λ = 0.3 on every pot | CONSISTENT | λ̂ within 0.05 of 0.3, inside its interval, not at the boundary | PASS, 4 of 4 | library 5.29 shown first |
| λ = 0 (no bias) | NOT CONSISTENT | not fitted | not applied | 5.18 stays first |
| λ = 0.3 on SB-caller pots, −0.3 on the others | NOT CONSISTENT | not fitted | not applied | 5.18 stays first, and the report says SB three-way calls are too wide |
| one pot without values | NO VERDICT | – | – | NO VERDICT |
| one flop a pot | NO VERDICT (the plan has 32) | – | – | NO VERDICT |

## Item 9: which library is shown first (S9)

* **Library 5.29 first:** library 5.29 (pf-5.29-3w-v1 at λ̂) is shown first if and only if C7 is CONSISTENT and H8
  PASSES.
* **Otherwise:** 5.18 stays first. If the SB-caller pots' pooled bias is negative with a 95% interval below 0, the report
  says: SB three-way calls in the 5.18 charts are too wide (the estimate gives the small blind more of a three-way pot
  than the solves do).
* **In this build:** 5.18 is first, and no library 5.29 exists.

## Untested (from the plan)

* The values of the seats that act second and last: only the first seat to act is measured.
* Stacks other than 25 and 40 bb; four-way pots; ICM; exact cards.
* Everything on your PC until the results return.
