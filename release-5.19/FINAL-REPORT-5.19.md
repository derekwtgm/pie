# EightMax 5.19: final development report (Phase 9: preflop with real postflop solves)

Build `eca9799e980fc6c0`, successor of 5.18 (`23205cbc12cae290`).

## 0. The short version

The brief for this phase: *Preflop with real postflop solves. Replace the equity-realization estimate with values
from actual postflop solves for the most common single-raised and 3-bet pots. Allow cold 3-bets and four-way pots.
Report how the ranges change.*

| | | Status |
|---|---|---|
| Allow four-way pots | chart model option `pf-5.19-v1`; four-way values estimated from pairs of ranges | **built**, tested; the values are not validated |
| Allow cold 3-bets | read as: a player who has not entered may call or 4-bet a 3-bet (a cold 3-bet of an open was already allowed) | **built**, tested |
| Values from actual postflop solves for the most common single-raised and 3-bet pots | 10 pots at 100 bb (7 single-raised, 3 3-bet), 8 at 25 bb (all single-raised); 504 flop solves; charts solved with them | **built**, and **failed its test** |
| Replace the estimate | rule written beforehand: only if the solved values are nearer on held-out flops and the rounds converge | **not replaced**: the estimate was nearer on 18 of 18 pots; the rounds did not converge |
| Report how the ranges change | four charts a depth, every position | **reported** (CONVERGENCE-5.19.md, section 6) |
| Trainers, evaluators, checkpoints, the 5.18 charts | no native file changed; the chart model without the option gives the bytes of 5.18 | **tested**: 225 configurations and 224 fixture cases, 0 differences |
| Windows script, launchers, ZIP, identity file, reports, branch | | delivered |
| Your PC, the GPU | | **untested** - and 5.11 to 5.18 with it |

I would rather hand you a clear negative than a chart I cannot stand behind. The new rules are in and usable. The
replacement of the estimate is not done, and I can say what it needs.

## 1. Baseline

The delivered 5.18 archive was extracted and rebuilt: 9 of 9 files identical; its thirteen self-tests pass; its
regression suite gave 733 tests, 731 passed, 1 failed, 1 skipped. The failure is the timing-dependent 5.10 test
that passes when run alone (it did). The suite ran while development had begun. VALIDATION-5.19.md, section 1.

## 2. What was built

* **`web/lib_deep.js`, option `model: 'pf-5.19-v1'`**: up to four players in a pot; cold calls and cold 4-bets
  against a 3-bet; `solved` values for listed pots. Without the option, the model of 5.18.
* **`web/lib_deeplib519.js`**: charts for 25 and 100 bb, eight seats: the rules with the estimate, and the rules
  with the solved values.
* **The Preflop tab**: a row "Chart" (5.18 / 5.19 rules / 5.19 rules + flop solves). 5.18 is shown first.
* **`tools/pf519.js`**: selection of pots, flop solves in parallel, rounds, damping, held-out flops, the
  flop-count study, range tables, the library file.
* **`EM.PostflopGame().evalRoot`**: the value of every hand against any opponent range under the solved
  strategies. The flop solver itself is untouched.
* `tests/v519.test.js` (7 tests), `tools/pf_ui519.js` (14 checks in a browser), `tools/pf519_identity.js`,
  `validate_windows519.ps1` (35 sections), two launchers.

## 3. Rules written before measuring, and their outcomes

| Rule | Outcome |
|---|---|
| B0: without the option, the model of 5.18 | holds: 21 of 21 cases, side by side with the 5.18 source |
| S1: flop solves reach 0.5% of the pot | 503 of 504; one at 0.64% |
| S2: corrections larger than twice the flop noise | 10 of 10 and 8 of 8 in round 1, fewer later; **the rule was defective** (it compared near-identical flops) and I do not rely on it |
| S3: on held-out flops the solved values are nearer than the estimate on at least 80% of the pots | **fails**: 0 of 10 (100 bb), 0 of 8 (25 bb) |
| S4: consecutive rounds within 1 point | **NOT CONVERGED**: 3.4 and 4.7 points at 100 bb, 26.7 and 8.3 at 25 bb; damped: 1.05 and 4.2 |
| D: the 5.19 chart is shown first only if S3 holds and S4 converged | the 5.18 chart is shown first at both depths |
| L: against the linked solver, if time allows | not run |

Amendments: three, **all written after something had been seen**: fresh solves instead of warm starts; damping of
the last round; the flop-count supplement and the second chart in the library. CONVERGENCE-5.19.md, section 7.

## 4. Why the solved values failed, and what would fix it

A hand class's value on a flop swings widely from flop to flop. Averaged over eight flops it is still mostly
noise: two independent eight- and four-flop estimates differ by 15 to 19 points of the pot, while the corrections
they are supposed to measure are 8 to 13 points. A chart solved with such values best-responds to the flops that
happened to be drawn. The rounds then chase each other.

The supplement (one pot, 64 flops): against a 32-flop reference the estimate is off by 4.9 points; values from 8
well-spread flops by 7.0, from 16 by 3.6, from 32 by 4.1 (the reference's own noise). So:

* **the estimate is better than I assumed** when the phase began: within about 5 points of the pot per hand class
  of real solves on this pot, with part of that being reference noise;
* **beating it needs on the order of 50 flops a pot or more**, a reference larger still, and that for every pot,
  round and depth. On this machine that is days. On your PC it is hours a depth (WINDOWS-TESTS-5.19.md, step 4);
* a cheaper route I did not take: fit the estimate's few parameters to the flop solves of each pot instead of
  correcting every hand class freely. That averages the noise over 169 classes. It would be "the estimate, fitted
  to solves of that pot", not "values from solves", which is why I did not substitute it for what you asked.

## 5. Proven, tested, untested

* **Follows from the construction:** at the reference ranges a corrected value is the solved value; at a fixed
  point of the rounds the estimate cancels (not reached); without the option nothing changes.
* **Tested:** the option and its refusals; the new rules in the tree; that every 5.18 line survives; solved values,
  `setSolved`, `dump`, `restore`; `evalRoot` (zero sum; one pot shared); the library against its recorded
  exploitability; the Preflop tab in a browser; the identity of everything native against the 5.18 binary; the
  self-tests of 5.7 to 5.18 on Linux, under Wine and on a hosted Windows runner.
* **Measured:** section 3.
* **Not established:** that either 5.19 chart is nearer to good play than the 5.18 chart. In particular the
  multiway values, on which the large shift at 25 bb rests, were never compared with a solve.
* **Untested:** everything on your PC and on the GPU.

## 6. Decisions I made that are yours to overrule

1. **"Cold 3-bets"** read as cold calls and cold 4-bets against a 3-bet (section 0). One word from you changes it.
2. **The 5.18 chart stays first, also against "5.19 rules".** My rule D spoke only of the solved values. For the
   rules-only chart I had written no rule, so I left the default alone. If you want the new rules shown first: it
   is one field in the library (`first`) and one line in `deepSrc` of `app.js`.
3. **I shipped the failed chart, labelled, rather than hiding it.** Its note says *Experimental* and gives the
   result. If you would rather not have it in the program, it is the third button and one entry in the library.
4. **A player who has not entered still folds to a 4-bet.** Allowing it would have doubled an already large tree
   (32,713 nodes at 100 bb against 2,016 in 5.18).
5. **Eight flops, ten pots, two depths** were set by the hours of this machine, in that order of sacrifice. In
   hindsight fewer pots and more flops would have been the better trade; the plan fixed the pots first.
6. **The postflop tree of the solves** has one bet size a street. Richer trees cost several times more a flop.
7. **Limped pots are not solved**, although the limped small-blind pot is the single most frequent flop at 25 bb
   (18%). The brief named single-raised and 3-bet pots.
8. **Screenshots of earlier releases left the archive** for a second file, because the archive was at the size
   limit of the repository. Nothing was deleted from the delivery.
9. **No Windows-side run of the chart model.** It is JavaScript in the page; the script checks that the right files
   are there, and WINDOWS-TESTS has a two-minute check by hand.

## 7. Unresolved, not done, or not established

* Replacing the estimate (section 4).
* Convergence of the rounds.
* The multiway values; limped and 4-bet pots; other depths; six seats; ICM with four-way pots.
* The comparison with the linked preflop-to-river solver, open since Phase 2.
* Whether Phase 10 should wait: it "depends on Phase 9". The rules it needs exist; solved values do not.
* From earlier phases, unchanged: ROADMAP.md.

## 8. What to run, and what to send back

WINDOWS-TESTS-5.19.md has the steps. In order of value:

1. `Run 5.19 focused validation.bat`: send `Windows-focused-validation-5.19.json`, `.txt`,
   `Windows-selftest518-5.19.json`.
2. `Run 5.19 Windows validation.bat` (GPU included): `Windows-validation-5.19.json`, `.txt`, the thirteen
   `Windows-selftest*-5.19.json`, `hardware-validation.json`.
3. The Preflop tab by hand (step 3): tell me if a number differs.
4. Optional, and the one thing that could turn this phase's negative into an answer: the 48-flop round on your
   processor (step 4): `heldout-1.json`, `chart-1.json`, `pots.json`.
5. Still open: the 5.13 `rbes` kit; `Run 5.14 equal-time comparison.bat`.
