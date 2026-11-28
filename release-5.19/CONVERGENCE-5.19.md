# EightMax 5.19: the measurements of Phase 9

Build `eca9799e980fc6c0`. Rules: `validation/5.19/plan.json`, written before the first value was computed; three amendments,
all written after something had been seen (section 7). Data: `validation/5.19/charts/`. Everything here was computed
on the development machine (4 processors). Nothing is a statement about the real eight-player game: no full solve of
it exists to compare with.

**No paired seeds, no equal-time comparison.** The chart model and the flop solver are deterministic and have no
seed, and the question is which of two ways of valuing a pot is nearer to flop solves, not which trainer is faster.
What stands in their place is the held-out test (S3).

## 1. What was computed

| | 100 bb | 25 bb |
|---|---|---|
| Seats, ante | 8, 0.1 bb each | 8, 0.1 bb each |
| Solved set (chosen from the 5.18 chart) | 10 pots: 7 single-raised, 3 3-bet | 8 pots, all single-raised |
| Their share of the flops seen without an all-in in the 5.18 chart | 45.2% (56.8% of the raised heads-up ones) | 58.1% (77.3%) |
| Their share in the final 5.19 chart | 35.8% | 39.2% |
| Flops a pot | 8, and 4 held out | 8, and 4 held out |
| Flop solves (rounds 1, 2, 4; held out) | 240 + 40 | 192 + 32 |
| Flop solves above 0.5% of the pot after 150 iterations (S1) | 1 of 280 (0.64%; round 4) | 0 of 224 |
| Processor hours of the flop solves in the rounds | 13.6 | 6.9 |
| Chart solves | 0.0020 to 0.0026 bb a hand | 0.0019 to 0.0024 bb |

At 25 bb a 3-bet pot almost never sees a flop without an all-in (0.2% of the flops of the 5.18 chart), so no 3-bet
pot is in the solved set there. The pots: `charts/s100/pots.json`, `charts/s25/pots.json`.

Postflop tree of every solve: one bet size a street (flop 33% of the pot, turn 75%, river 75%), raises all-in, at
most three bets a street, no flop lead by the preflop caller; exact hands; solved to 0.5% of the pot.

## 2. S3, the held-out flops: the solved values FAIL

After the last round every pot was solved again on four flops that no round had used, with the ranges of the final
chart. Error = reach-weighted mean absolute difference, in points of the pot, between the held-out values of the
hand classes and (a) the estimate, (b) the values the chart used.

| | pots | estimate nearer | solved values nearer | error of the estimate | error of the values used |
|---|---|---|---|---|---|
| 100 bb | 10 | **10** | 0 | 10.3 to 16.3 | 15.4 to 18.9 |
| 25 bb | 8 | **8** | 0 | 11.4 to 16.9 | 15.8 to 18.6 |

By the rule, the statement "the solved values are nearer than the estimate" is **not made** for either depth. More
than that: on every one of the 18 pots the estimate was nearer. Both errors are dominated by the four held-out flops
themselves (section 4), so the table does not say how good the estimate is; it says that values from eight flops are
worse than it.

## 3. S4, the rounds: NOT CONVERGED

Largest move of any first-in frequency, or of any position's calling or 3-betting frequency against an open, in
points. Threshold 1.0.

| | 0 to 1 | 1 to 2 | verdict as planned | 3 to 4 (damped, amendment 2) | verdict |
|---|---|---|---|---|---|
| 100 bb | 3.36 | 4.66 | NOT CONVERGED | 1.05 | NOT CONVERGED |
| 25 bb | 26.74 | 8.34 | NOT CONVERGED | 4.18 | NOT CONVERGED |

At 100 bb the button's first-in frequency went 52.3, 54.1, 49.5 over rounds 0 to 2: the rounds swing. Averaging
the corrections of the rounds (amendment 2, made after seeing that) brought the last move to 1.05 points at 100 bb,
still above the line. At 25 bb the small blind's raise-first-in frequency moved by 27 points in the first round
(from 6.8%); that is the noise of section 4 acting on a decision that was close.

## 4. S2, flop sampling, and why its verdicts are not relied on

The rule compared values from the flops at even positions of the list with those at odd positions.

| | round 1 | round 2 | round 4 |
|---|---|---|---|
| 100 bb: size of the corrections, points of the pot | 8.7 to 12.7 | 8.6 to 10.2 | 8.3 to 10.2 |
| 100 bb: noise by the rule | 4.1 to 5.4 | 4.4 to 5.6 | 4.5 to 5.9 |
| 100 bb: RESOLVED (size > 2 noise) | 10 of 10 | 3 of 10 | 2 of 10 |
| 25 bb: size | 9.4 to 11.6 | 8.9 to 12.1 | 8.9 to 11.3 |
| 25 bb: noise by the rule | 4.0 to 5.4 | 4.3 to 5.3 | 4.6 to 5.3 |
| 25 bb: RESOLVED | 8 of 8 | 7 of 8 | 5 of 8 |

**The noise figures are too low, and the defect is mine.** The stratified choice of eight flops is
`AsTh6d AsTh6h Ks9h8d Ks9h8s Qs9h3s Js8h4h 8s6h3d 8s6h3h`: four pairs of near-identical flops at neighbouring
positions, no paired board, no board below eight-high. The even/odd split therefore compared almost the same flops
with each other. The held-out flops (`AsQh6s Qs9h3d Ts7h5d 7h7s4d`) show the real spread: values from the eight
flops differ from values on the four by 15 to 19 points. I report the RESOLVED counts because the rule was written;
they should not be read as evidence that the corrections are real.

## 5. Supplement (amendment 3, after the result): how many flops does a pot need?

One pot, 25 bb, button opens and the big blind calls, ranges of the damped chart of round 3, solved on 64
stratified flops. The 32 flops at odd positions are the reference. Distance of the values from k of the other
flops, spread evenly, to the reference; and of the estimate to the reference.

| | points of the pot |
|---|---|
| The estimate against the reference | **4.9** |
| 2 flops | 16.0 |
| 4 flops | 10.0 |
| 8 flops | 7.0 |
| 12 flops | 6.7 |
| 16 flops | 3.6 |
| 24 flops | 4.2 |
| 32 flops | 4.1 |

k neighbouring flops instead of k spread evenly are far worse (8 neighbouring: 11 to 16; 16: 9 to 11).

Reading, with care: one pot, one depth, a reference of 32 flops that has noise of its own (the last three rows sit
on it). (1) The estimate is within about 5 points of flop solves on this pot, reference noise included: it is
better than the held-out table of section 2 makes it look. (2) Values from flop solves reach the estimate's level at
about 16 well-spread flops, and nothing in this table shows them beating it at 32. To show an improvement over the
estimate one would need a reference of well over 32 flops and more flops in the rounds: on this machine about 130
processor-seconds a flop at 25 bb and 160 at 100 bb, per pot and round.

## 6. How the ranges change (R)

Frequencies in percent. "5.18": the packaged chart. "5.19 rules": the new rules with the estimate (round 0).
"5.18 rules + solves": the 5.18 tree with the solved values of round 1. "5.19 rules + solves": the final chart
(round 4). A difference of 2 points or more is called a change.

### 100 bb

| | UTG | UTG+1 | MP | HJ | CO | BTN | SB | BB |
|---|---|---|---|---|---|---|---|---|
| **First in: raise** | | | | | | | | |
| 5.18 | 13.8 | 15.3 | 18.3 | 23.5 | 30.5 | 49.9 | 28.3 | |
| 5.19 rules | 15.7 | 18.1 | 21.2 | 25.6 | 33.9 | 52.3 | 28.5 | |
| 5.18 rules + solves | 13.8 | 14.9 | 18.8 | 22.6 | 29.7 | 50.2 | 25.5 | |
| 5.19 rules + solves | 15.7 | 18.0 | 21.2 | 25.3 | 33.2 | 51.9 | 22.6 | |
| **Facing an open: call** | | | | | | | | |
| 5.18 | | 0.0 | 0.0 | 0.0 | 0.5 | 2.0 | 5.1 | 29.3 |
| 5.19 rules | | 1.6 | 1.9 | 2.8 | 3.1 | 5.1 | 7.9 | 29.4 |
| 5.18 rules + solves | | 0.0 | 0.0 | 0.0 | 1.0 | 3.2 | 7.5 | 33.7 |
| 5.19 rules + solves | | 1.6 | 2.2 | 2.6 | 4.7 | 6.2 | 9.7 | 30.8 |
| **Facing an open: 3-bet** | | | | | | | | |
| 5.18 | | 9.8 | 10.9 | 12.1 | 13.4 | 15.4 | 13.3 | 11.0 |
| 5.19 rules | | 7.2 | 7.8 | 8.7 | 10.8 | 13.1 | 11.2 | 11.4 |
| 5.18 rules + solves | | 9.7 | 11.0 | 12.5 | 16.4 | 16.4 | 12.9 | 11.4 |
| 5.19 rules + solves | | 7.2 | 7.7 | 8.9 | 10.2 | 12.9 | 10.6 | 11.4 |
| **Not entered, facing a 3-bet (5.19 rules): call / 4-bet** | | | 2.6 / 1.5 | 2.7 / 1.7 | 3.0 / 1.9 | 3.4 / 2.2 | 2.0 / 2.9 | 3.4 / 2.9 |

Small blind first in, limp: 51.7 (5.18), 51.5 (5.19 rules), 56.6 (5.19 rules + solves).
Flops without an all-in: heads-up 98.2%, three-way 1.8% (5.18); 95.0%, 5.0%, four-way 0.02% (5.19 rules); 93.5%,
6.5%, 0.03% (5.19 rules + solves).

**What the rules do at 100 bb** (5.18 against 5.19 rules, same estimate): every position from UTG to the button
opens 2 to 3 points wider; 3-bets against an open fall by 2 to 3 points in every position before the big blind;
calling an open appears where 5.18 had none (1.6 to 5.1%); three-way flops rise from 1.8 to 5.0%; four-way flops
exist and are rare.

**What the solved values do** (5.19 rules against 5.19 rules + solves): the small blind raises first in less (28.5
to 22.6) and limps more. No other number moves by 2 points. Given sections 2 to 4 this is not a finding about
poker; it is what eight flops produced.

### 25 bb

| | UTG | UTG+1 | MP | HJ | CO | BTN | SB | BB |
|---|---|---|---|---|---|---|---|---|
| **First in: raise** | | | | | | | | |
| 5.18 | 15.4 | 17.8 | 20.7 | 24.7 | 30.1 | 40.1 | 7.7 | |
| 5.19 rules | 19.4 | 22.4 | 25.2 | 28.5 | 34.9 | 44.8 | 6.8 | |
| 5.18 rules + solves | 16.5 | 18.2 | 20.9 | 24.7 | 31.3 | 42.8 | 33.6 | |
| 5.19 rules + solves | 19.8 | 22.4 | 25.3 | 29.4 | 34.9 | 46.5 | 26.2 | |
| **Facing an open: call** | | | | | | | | |
| 5.18 | | 1.4 | 1.8 | 2.3 | 3.1 | 5.6 | 7.0 | 40.5 |
| 5.19 rules | | 7.4 | 8.2 | 9.0 | 9.8 | 11.3 | 10.8 | 37.6 |
| 5.18 rules + solves | | 0.8 | 1.0 | 1.9 | 3.3 | 7.0 | 9.8 | 42.7 |
| 5.19 rules + solves | | 7.8 | 8.5 | 9.5 | 10.7 | 12.2 | 12.1 | 34.6 |
| **Facing an open: 3-bet (all-ins included)** | | | | | | | | |
| 5.18 | | 8.4 | 9.0 | 9.5 | 10.6 | 11.4 | 14.6 | 10.5 |
| 5.19 rules | | 2.9 | 3.5 | 4.3 | 5.5 | 7.2 | 11.4 | 11.7 |
| 5.18 rules + solves | | 9.3 | 10.1 | 10.2 | 10.8 | 11.7 | 15.2 | 12.4 |
| 5.19 rules + solves | | 2.9 | 3.4 | 4.1 | 5.4 | 6.9 | 11.5 | 13.1 |
| **Not entered, facing a 3-bet (5.19 rules): call / 4-bet** | | | 2.3 / 0.3 | 2.4 / 0.4 | 2.5 / 0.3 | 2.8 / 0.2 | 3.3 / 0.1 | 4.8 / 0.1 |

Small blind first in: limp 62.1, all-in 15.1 (5.18); 62.4, 15.7 (5.19 rules); 45.2, 7.3 (5.19 rules + solves).
Flops without an all-in: heads-up 93.5%, three-way 6.5% (5.18); 83.2%, 16.6%, four-way 0.20% (5.19 rules); 79.6%,
20.2%, 0.25% (5.19 rules + solves).

**What the rules do at 25 bb:** much more than at 100 bb. Opens widen by 4 to 5 points; calls against an open go
from 1 to 6% up to 7 to 11%; 3-bets fall to about a third in early and middle position; three-way flops go from 6.5
to 16.6%. **This shift rests on the estimate for three- and four-way pots**, which combines pairs of ranges and was
never compared with a multiway solve. It may be right that the 5.18 rule (one cold caller) suppressed calling; the
size of the effect is not established.

**What the solved values do at 25 bb:** the small blind stops limping and jamming and raises (6.8 to 26.2); the
big blind calls an open less (37.6 to 34.6). Same caveat as above, and stronger: these rounds moved by up to 27
points.

## 7. Amendments

1. *After seeing* that the charts of rounds 1 and 2 at 100 bb had stopped at 0.014 and 0.016 bb: every round's chart
   is solved from zero regrets; rounds 1 and 2 were solved again with the values they had (the earlier ones:
   `charts/s100/warm/`). The flop solves of round 2 had used the ranges of the loosely solved chart 1.
2. *After seeing* that the rounds swing: the last round is damped (mean of the corrections of rounds 1, 2 and 4;
   chart 3 = mean of 1 and 2 without new solves), and S4 is applied a second time to charts 3 and 4.
3. *After seeing* the held-out result and the list of flops: the supplement of section 5; two 5.19 charts a depth in
   the library; the statement that the S2 verdicts are not relied on.

## 8. Not done (rule L)

The comparison with the linked preflop-to-river solver, carried forward from Phase 2, was planned "only if time
allows". It was not run.
