# EightMax 5.34: stated before measuring

These files were committed after `plan-5.34.json` (f73ec6f) and before any flop of 5.34 was solved: no reference solve, no
retest solve, and no timing solve on the development machine had run. The user's round-2 results zip has not arrived.

* `refset-5.34-v1.json`: the 164 fresh reference flops, drawn with the plan's seed (mulberry32 5340001) by
  `tools/pf534.js draw`. Drawn twice, byte for byte the same. The 292 excluded flop classes (the 5.26 reference and
  flopset-5.32-v1) hold 20.4% of the flop weight. So the reference stands for the other 79.6%.
* `kit534c-pots.json`, `kit534c-times.json`: the pot records of the chart check and the runtime estimate. The 7 records of
  part 1 are those of the round-2 kit. Making them again with `references()` on R1 gives them exactly, which checks the
  procedure. UTG Raise 2, BB Call 1 at R1 holds 3.62% of deals.
* `power534.py`, `power534.json`, `power534.log`: the power statement of plan part1_G534.power. It is reported and does
  not decide anything.

**How likely G534 is to pass if the true gain is what Stage A measured: 99.7% of 1,000 simulated references (Monte Carlo
standard error 0.2 points).** The lower bound of the pooled gain was above 0 in all 1,000. In 3 of them a pot's point
gain fell below 0:

* CO Raise 2, BB Call 1: 0.3%;
* HJ Raise 2, BB Call 1: 0.3%;
* BTN Raise 2, BB Call 1: 0.1%.

On the Stage A data themselves (ranges of chart E, weighted by the R1 shares), the pooled gain is 41.64e-4, with a lower
bound of 27.46e-4.

Before it was used, the recomputation matched every Stage A number and every item-11 number to 8.6e-14 (relative).

**Limits.**

* The ranges of R1 differ from those of chart E, where Stage A measured.
* The fresh reference leaves out 20.4% of the flop weight.
* 164 flops stand in for the truth.
* The percentile bootstrap is approximate.

**The retest of UTG Raise 2, BB Call 1 (plan part2_retest.chance).** If the pot gains nothing, the chance that it passes
this time is at most about 2.5%. The chance that it passes at least one of its two attempts is at most about 5% (union
bound), against 2.5% for a single attempt. Both figures are approximate, because the bootstrap is approximate.
