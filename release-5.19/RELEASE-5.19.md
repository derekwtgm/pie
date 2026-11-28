# EightMax Windows 5.19

Build `eca9799e980fc6c0`. Successor of 5.18 (`23205cbc12cae290`). This is **Phase 9** of the ten-phase plan: preflop with
real postflop solves; cold actions against 3-bets; four-way pots.

**The short version, and it is a mixed one.**

* **The preflop chart model now allows four players in a pot, and a player who has not entered may call or
  re-raise a 3-bet.** Built, tested, and its effect on the ranges is reported. New charts with these rules are in the
  program for 25 bb and 100 bb, eight seats.
* **Hand values from actual flop solves can now replace the estimate, pot by pot.** The machinery is built and
  tested: the ten (100 bb) and eight (25 bb) most frequent raised heads-up pots were solved on flops, in rounds, and
  charts were made from the values.
* **Those values failed the test I wrote for them before measuring.** On held-out flops the old estimate was nearer
  than the solved values on 18 of 18 pots, and the rounds did not settle. Eight flops a pot, which is what this
  machine could afford, are too few. So the estimate is **not replaced**: the chart with solved values is in the
  program, labelled *Experimental* with its result, and is not the chart shown first.
* **A supplement says what it would take:** on one pot, values from flop solves reach the estimate's accuracy at
  about 16 well-spread flops and are not shown to beat it at 32. The estimate itself was within about 5 points of the
  pot of 32-flop solves there.
* **The 5.18 charts are still the ones shown first**, at every depth. Nothing about them changed: without the new
  option the chart model gives the bytes of 5.18.

No trainer, no evaluator, no grouping, no checkpoint and no native source file changed. The programs are rebuilt
because the interface inside them changed.

First thing to do on your PC: **WINDOWS-TESTS-5.19.md**. Reports: FINAL-REPORT-5.19.md, CONVERGENCE-5.19.md (all the
numbers), MATHEMATICAL-VALIDATION-5.19.md, VALIDATION-5.19.md, BUILD-5.19.md.

## What is new

### 1. The model option `pf-5.19-v1`

The 15-100 bb preflop charts come from a model in JavaScript (`source/web/lib_deep.js`). With
`model: 'pf-5.19-v1'` in its configuration:

| | 5.18 | pf-5.19-v1 |
|---|---|---|
| Players in a pot | at most 3 | at most 4 (`maxIn: 3` keeps three) |
| A player who has not entered, facing a 3-bet | folds | may fold, call or 4-bet (`cold: false` keeps the fold) |
| A player who has not entered, facing a 4-bet | folds | folds |
| A second cold caller of an open | only the big blind | any seat, while fewer than four are in |
| Value of a heads-up pot that sees a flop | the estimate | the estimate, plus a correction from flop solves for the pots listed in `solved` |
| Value of a three-way pot | pairs of ranges | the same |
| Value of a four-way pot | - | pairs of ranges, one step further; an estimate, never solved |
| ICM | yes | yes with `maxIn: 3`; four-way pots are for chip values only, refused otherwise |

Without `model` the configuration means what it meant in 5.18 and gives the same packed strategies.

**On the words "cold 3-bets".** In 5.18 a player who had not entered could already 3-bet an open. What 5.18 did not
allow was acting against a 3-bet without having entered: the cold call and the cold 4-bet. That is what I built. If
you meant something else, say so.

### 2. Charts in the program

Preflop, 15-100bb, eight seats, 25 bb or 100 bb: a new row **Chart** with three choices.

* **5.18**: the chart of 5.18. Shown first.
* **5.19 rules**: the new rules, every pot valued with the estimate.
* **5.19 rules + flop solves**: the new rules, the listed heads-up pots valued with flop solves. Its note says
  *Experimental* and gives the held-out result.

The choice is remembered. Other depths and the six-seat table have the 5.18 chart only.

### 3. The tool: `source/tools/pf519.js`

Needs Node.js; it is how the charts were made and how more can be made (other depths, more flops).

    node pf519.js select  <stack> <K> <dir>        the K most frequent raised heads-up pots of the 5.18 chart
    node pf519.js round   <stack> <dir> <r>        round r: flop solves with the ranges of chart r-1, then the chart
    node pf519.js average <stack> <dir> <r> 1,2    a chart from the mean of the values of rounds
    node pf519.js heldout <stack> <dir> <r>        the pots again on flops no round used
    node pf519.js flopstudy <stack> <dir> <r> <pot> <N>   values against the number of flops, one pot
    node pf519.js stats   <stack> <dir>            the range tables
    node pf519.js library <out.js> <stack>=<dir>:<r> ...  the library file of the program

`PF519_FLOPS` sets the flops a pot (the charts here: 8), `PF519_JOBS` the parallel solves (each needs about 1 GB).

## What the measurement says

Details and every table: CONVERGENCE-5.19.md.

* **Rules alone, 100 bb:** opens 2 to 3 points wider from UTG to the button (button 49.9% to 52.3%); 3-bets against
  an open 2 to 3 points lower; calls against an open appear (1.6 to 5.1%); three-way flops 1.8% to 5.0%; four-way
  flops 0.02%.
* **Rules alone, 25 bb:** a much larger shift: opens 4 to 5 points wider, calls against an open from 1-6% to 7-11%,
  3-bets down to about a third in early position, three-way flops 6.5% to 16.6%. This rests on the model's estimate
  for multiway pots, which has never been compared with a multiway solve. I would not play from it.
* **Solved values:** corrections of 8 to 13 points of the pot per hand class; held-out error 15 to 19 points against
  10 to 17 for the estimate; rounds moving by 1.05 (100 bb, damped) to 27 points (25 bb, first round).

## Limits

* **The estimate is not replaced.** That part of the phase is built and failed its test at the size this machine
  could run.
* **Solved pots are heads-up, raised once or twice, without an all-in.** Limped pots, 4-bet pots and every multiway
  pot use the estimate in every chart.
* **The flop solves use one bet size a street and all-in raises.** With richer trees the values would differ.
* **Hands of a class are averaged over eight flops**; that is the weakness, see above.
* **Two depths, eight seats.** Other depths and six seats: 5.18 charts only.
* **Nothing here is compared with a solve of the whole game.** The comparison with the linked preflop-to-river
  solver (open since Phase 2) was not run.
* **Four-way pots with ICM are refused.**

## Checkpoints and old studies

Nothing changed. The chart model has no checkpoint; its library says which model made a chart
(`EM.DEEP_LIB519.model`), and a chart loaded into another tree is refused ("does not match this tree").

## Files

`EightMax-Windows-5.19.zip` (about 76 MiB). New beside it: `EightMax-5.19-screenshots-5.9-to-5.18.zip`, 32 screenshots
of earlier releases' interface tests that were taken out of the release archive because it had reached the 100 MiB
limit of the repository; each folder says which files moved, with their SHA-256. The archive of 5.12,
`EightMax-5.12-evidence-2.3-to-5.8.zip`, is unchanged and not delivered again.

`validate_windows519.ps1` is the 5.18 script with one section added ("preflop 5.19").
