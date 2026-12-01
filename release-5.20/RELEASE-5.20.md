# EightMax Windows 5.20

Build `85e8d7f80087729b`. Successor of 5.19 (`eca9799e980fc6c0`). This is **Phase 10**, the last phase of the ten-phase plan:
cash games: rake, a no-ante default, straddles, stacks deeper than 100 bb.

**The short version.**

* **Rake**, under one rule named `cash-5.20-v1`: a rate up to 25%, an optional cap, no flop no drop. It is in the
  multiway trainer, the exact evaluators, the JavaScript engine and the heads-up postflop solver (JavaScript and both
  WebAssembly cores, the native solver; the GPU path refuses rake and the solve runs on the processor).
* **A straddle**: 2 bb by the first seat to act, in preflop studies of three or more seats.
* **Cash charts at 100 to 250 bb**, 6 and 8 seats, no ante, rake 5% capped at 3 bb: a new source **Cash 100–250bb** in
  the Preflop tab. They are approximate: postflop play is the estimate of 5.18, and the rake after the flop uses a
  factor measured on one kind of pot.
* **Does training with the rake matter?** On the river game with exact cards, a strategy trained with the rake has
  the lower NashConv in the raked game in 5 of 5 seeds, for both rakes measured. Ignoring a 5% rake capped at 1 bb
  costs 0.30 points of the pot (small by the rule); ignoring 10% without a cap costs 1.0 point (large). The rake
  costs no measurable time per deal.
* **Two results went against what I wrote down beforehand**, and both are reported, not hidden: a correctness check of
  the heads-up solver's cores (C1(d)) failed as written on 2 of 4 boards, and on the grouped flop game with the capped
  rake the strategy trained without rake came out better (C2a, reported there, required only on the river game).
* **Without the new options every program writes the bytes of 5.19 in every integrated check** (B0); final chain:
  B0(a) identity against 5.19 (225 configurations) exit 0; B0(a) identity against 5.19 (every fixture, default and rbes, both stream kinds, one deal and frozen batches) exit 0 (224 of 224 identical); B0(c) chart model without a model and with pf-5.19-v1 against 5.19 exit 0 (54 of 54 comparisons identical (98 s)); B0(d) heads-up solver without rake, JavaScript, wasm-simd, wasm-scalar and native: all 12 spots identical to the 5.19 recording for each (exit 0); B0(d) test_gpu.c emulator, turn spots (turn, turn_icm, turn_c16): 5.19 twice and 5.20 identical (f68b52c57aa28999) exit 0; its flop spots not run; B0(e) fixture generator --check exit 0 (26 identical); B0(f), B0(i) JavaScript engine against 5.19 exit 0 (119 of 119 spots identical (200 JavaScript iterations each)); B0(g), B0(i) training continued across versions exit 0 (counts {"configurations": 25, "compared": 24, "identical": 24, "stopped": 1, "notApplicable": 0, "protocols13": 4, "protocols13Identical": 4} ok True); B0(h) gameHash of every fixture spec against 5.19 exit 0 (82 of 82 specs of 26 fixtures identical). Narrowed: the GPU emulator's flop spots were not run (about an hour each). Programs 5.10 to 5.19 refuse
  every cash object (B1).

First thing to do on your PC: **WINDOWS-TESTS-5.20.md**. Reports: FINAL-REPORT-5.20.md, CONVERGENCE-5.20.md (all
the numbers), MATHEMATICAL-VALIDATION-5.20.md, VALIDATION-5.20.md, BUILD-5.20.md.

## What is new

### 1. The rake rule `cash-5.20-v1`

| | |
|---|---|
| Rate | above 0, at most 0.25 |
| Cap | optional, in bb; one cap per hand, however many players |
| What is raked | the contested chips T: every pot layer except the uncalled excess, which goes back to its owner unraked |
| Amount | exactly rate × T, then the cap; no rounding to increments |
| No flop, no drop | a hand that starts preflop and ends preflop with one player left is not raked; a preflop all-in that runs the board out is raked; in a study that starts on the flop, turn or river every end of the hand is raked, folds included |
| Who pays | every winner, in proportion: each layer is paid out times (T - R) / T; folded seats are never charged |
| Refused with | tournament payoffs (any ICM model), ICM requests, shove mode |

Card rooms differ (main pot first, rounding, caps by the number of players); these are the choices of this
identifier. Without a rake the old code runs unchanged.

### 2. The straddle

Only seat 0 (UTG; three-handed the button) posts it, only 2 bb, only in preflop studies of three or more seats. The
next seat acts first, faces 2 bb, and the minimum raise is to 4; the straddler acts last preflop and keeps its option.
Anything else is refused ("5.20 supports a 2 bb straddle by the first seat to act only").

### 3. Studies, files and what is reported

* A cash study's spec has `"protocol": 5`, the protocol it would otherwise have (`baseProtocol` 1, 3 or 4) and a
  `cash` object with the rake and/or the straddle.
* Cash states have their own magics (`EMMC4`, `EMMC1`, `EMMC3`, `EMMCG`) and headers with
  `payoffModel: cash-5.20-v1` and a `payoffKey` of the rules. JavaScript checkpoints of cash studies have the engine
  `multiway-cash-5.20-v1`; a raked heads-up solution is saved as `EM8SOL3`. Plain studies write what 5.19 wrote.
* 5.20 refuses a cash state in a plain study, a plain state in a cash study, and a state of other cash rules.
* **A raked game is not constant-sum**, so it has no exploitability in the usual sense. Exact evaluations report
  NashConv and each seat's gain, with `"exploitability": null` and the note `raked game: not constant-sum`. A
  straddle without rake changes nothing in what is reported.
* `mwcli --translate` may carry a strategy between two studies that differ only in rake (the trees must be the same).
  That is how a strategy trained without rake is scored in the raked game.

### 4. The heads-up postflop solver

The Postflop tab has the fields **Rake %** and **Cap (bb)** (empty: no rake) and a tree preset **Cash deep** (the
flop c-bet of the preflop raiser 33%, turn and river 75%, raises 3x, re-raises all-in; offered, not the default). A
raked solve shows "average gain from deviating (raked game)" where an unraked one shows exploitability, and the stop
target compares that number. With the GPU box on, a raked solve runs on the processor ("rake is computed on the
processor in 5.20").

### 5. Cash charts: the chart model option `cash-5.20-v1`

| | Cash model default |
|---|---|
| Tree rules | those of 5.18: at most three players in a pot, no cold calls or 4-bets of a 3-bet (`maxIn: 4`, `cold: true` are accepted) |
| Ante | none |
| Sizes | open 2.5, small blind 3, isolation 4, 3-bet 3x in position and 4x out of position, 4-bet 2.3x, 5-bet 2.2x and all-in (a 5-bet below all-in exists only where it fits under 45% of the stack) |
| Stacks | 5 to 250 bb |
| Straddle | optional (n >= 3); nobody limps a straddled pot (a simplification); the default opens double (5, small blind 6) |
| Rake | at every pot that sees a flop: all-in pots the rule's rake; other pots rate × pot × a growth factor g, capped; a preflop fold-out is not raked |

The growth factor stands for the chips that go in after the flop. It was measured by flop solves of one pot, the
button's open called by the big blind, six seats, at 100 and 200 bb: 2.43 and 2.42. The library uses **2.4 at every
depth** (150 bb interpolated, 250 bb extrapolated and untested) and applies it unchanged to 3-bet, 4-bet, limped,
multiway and straddled pots and to eight seats; none of those was measured.

**The library** (`web/lib_deeplib520.js`, `EM.DEEP_LIB520`): 6 and 8 seats, 100, 150, 200 and 250 bb, no ante, rake 5%
capped at 3 bb, no straddle: packed exploitability 8x100 0.00176, 8x150 0.00183, 8x200 0.00149, 8x250 0.00169, 6x100 0.00163, 6x150 0.00184, 6x200 0.00188, 6x250 0.00199 bb per hand (seats x depth), each at most 0.002 and each loading to its recorded value. Every chart's note says what it is: the estimate of 5.18, fitted at 25 and
60 bb with an ante, so every cash depth lies beyond it; the growth factor and where it is untested; "Approximate;
not a solve of the whole game". The cash charts are a separate source; the tournament charts are shown first
wherever they were.

### 6. Interface

* **Preflop**: the source **Cash 100–250bb** (depth chips, the note, the rake a flop pot pays, and a custom cash form:
  stack 20-250, rake, cap, straddle, sizes, the tree rules). The table switch chooses 8 or 6 seats.
* **Multiway**: a box **Cash game** in the study form (rake %, cap; straddle for preflop studies of three or more
  seats). Turning it on sets the ante to none for the new spot; with a straddle the opening sizes are raise-to amounts
  over 2 bb (default 5), and an open below 4 bb is warned about.
* **Postflop**: section 4.
* **Fixed, a 5.19 bug**: a custom 15–100bb solve made the Preflop tab throw (`renderDeep`); it now shows the chart.

### 7. Tools

`tools/gen_deep520.js` makes cash charts and the library; `tools/pf520.js` solves a chart's pot on flops and computes
the growth factor (Node.js; BUILD-5.20.md). `mwcli --selftest520` checks the rules on any PC.

## What the measurement says

Details and every table: CONVERGENCE-5.20.md. Units: points of the starting pot (100 × NashConv / 2 / pot0).

* **Cost per deal (C3):** raked over plain seconds, median of five seeds, 0.995 (river), 0.989 (turn), 0.976 (flop).
  Not noticeable (no seed above 1.05), and every median lies within 0.97 to 1.03, so by the plan's rule C2 the same
  number of deals is equal time in C2.
* **The river game with exact cards (C2, the verdict game), 10,000,000 deals, five seeds:** with 5% capped at 1 bb the
  raked strategy is at 0.345 to 0.350, the plain one at 0.646 to 0.662: training with the rake **holds** (C2a) and
  ignoring it costs 0.30 to 0.31 points (**small**). With 10% and no cap: 0.315 to 0.328 against 1.320 to 1.337:
  **holds**, 1.00 to 1.02 points (**large**).
* **Turn and flop (grouped hands, on top of their grouping error):** with 10% the cost is large on both (0.76 to 0.88
  and 0.67 to 0.81). With 5% capped at 1 bb it is small on the turn, and on the flop C2a **fails**: the plain
  strategy has the lower NashConv in the raked game in 5 of 5 seeds.
* **The charts (C4):** dropping the 0.1 bb ante, adding the rake, the straddle and depth each move many frequencies by
  more than 2 points. The rake mostly moves the small blind (less limping, more raising), the big blind's call of an
  open, and the opener's answer to a 3-bet (fewer calls, more 4-bets). From 100 to 250 bb the charts change less at
  each step (changes over the plan's statistics: 6 seats 10, 8, 2; 8 seats 11, 8, 6).

## Limits

* **No convergence guarantee in a raked game.** Every trainer here is a CFR variant; its guarantee is for constant-sum
  games. C2a is the only evidence, on three heads-up games at 20 bb. The diagnostics run after the measurement say
  the raked trainer is slower on flop games; they change no verdict.
* **C1(d) failed as written** on 2 of 4 boards: the exploitability after 100 iterations, JavaScript against both
  WebAssembly cores on Qh8s4d and native against JavaScript on Jc9c3h. What passed, for the JavaScript core and both
  WebAssembly cores: their shared rake array; their root values of the uniform strategy, but only with "1e-6 P0 per
  hand" read per unit of opponent weight (read literally, Ks7d2c fails by about 10%). The closed-form river spot
  passed for every core, native included, within 0.015. The native solver has no full-precision check of its rake
  array or root values: in C1(d) it is checked by the closed form and by its exploitability after 100 iterations
  against JavaScript, which passed on Ks7d2c, Qh8s4d and Td6s5s and failed on Jc9c3h (the regression suite also
  compares its terminal rakes with the JavaScript ones within 1e-6 P0 on one river and one turn spot). The native-against-JavaScript failure
  was not traced (FINAL-REPORT-5.20.md, section 5).
* **The cash charts rest on two estimates**: postflop play (fitted at shallower stacks with an ante) and the growth
  factor (one pot, six seats). The C5 flop solves put the estimate's realization about 8.5 to 8.9 points of the pot
  from the solved values; that is descriptive and was not made a rule.
* **Straddled charts were never compared with any solve.** In the chart model nobody limps a straddled pot, and the
  straddler is sized as a blind.
* **A custom rate or cap reuses the growth factor measured at 5% capped at 3 bb.** The form says which way that errs.
* **Base-1 cash trees whose earlier contributions are unequal** are not pot-checked when mwcli loads them: they
  are trusted as the page's JavaScript writes them (untested); a spec written by hand is trusted too.
* **A 5.19 defect, found in review and not changed:** a tour-5.15 or satellite study trained from the page on the
  desktop host cannot import the host's state (the import compares against the study id before derivation).
* **B0 was narrowed after the plan was stamped:** the GPU emulator's flop spots were not run (about an hour each with
  the emulator's 512 threads); its turn spots were run and were identical to 5.19's. This is recorded; it is not an
  amendment of the plan.
* **The comment at the top of `validate_windows520.ps1` is stale:** its "status" paragraph and its list of report
  names are those of the 5.19 script (they name the 5.10 report files). The script writes
  `Windows-validation-5.20.*` and `Windows-focused-validation-5.20.*` (WINDOWS-TESTS-5.20.md has the right names).
  The script is part of the build's fingerprint, so the comment was not changed after validation.

## Checkpoints and old studies

Plain studies, states, checkpoints and solutions of 5.19 load and continue as before. Tested to the byte: training
continued from a 5.19 save on 24 of 25 configurations (the 25th has no reference: 5.19's own run stops at the memory
budget), protocols 1 and 3 on 4 of 4. A cash object is refused by 5.10 to 5.19 (430 of 430 runs; B1).

## Files

`EightMax-Windows-5.20.zip` and its identity file, written by `validation/5.20/release520.py`: about 84 MiB. Delivered in
release-5.20/ of the delivery branch, beside this archive: the ZIP, its identity file, the delivery checksums, the Linux programs and the reports of the hosted runner. The side archives are unchanged and not delivered again: `EightMax-5.12-evidence-2.3-to-5.8.zip` is in
release-5.12/ (delivered with 5.12), `EightMax-5.19-screenshots-5.9-to-5.18.zip` in release-5.19/ (delivered with
5.19).

`validate_windows520.ps1` is the 5.19 script with one section added ("cash 5.20"); the launchers are
`Run 5.20 focused validation.bat` and `Run 5.20 Windows validation.bat`.
