# EightMax 5.20: the measurements of Phase 10

Build `85e8d7f80087729b`. Rules: `validation/5.20/plan.json`, stamped 2026-11-29T05:24:29Z, before the first measurement; it has
no amendments. Two diagnostics were run after the measurement to explain two results (section 4); they are labelled
as such and change no verdict. Data: `validation/5.20/measure` (C2, C3), `c4`, `c5`, `diagnostics`. Everything was
computed on the development machine (4 processors, no GPU).

**Paired seeds and equal time.** C2 and C3 use the seeds 5201 to 5205 in every arm. C3 measured what the rake costs
per deal: every median ratio lies within 0.97 to 1.03, so by the rule written beforehand (plan C2) the same number
of deals is the same time, and equal deals are the primary comparison of C2. C4 and C5 solve deterministic models and have no seed.

## 1. What was measured

| | Games or charts | Budget | Measure |
|---|---|---|---|
| C3 | ot-river, ot-turn, ot-flop of 5.18 (20 bb stacks), rake A against none | 10,000,000 deals, one core, order plain, raked, raked, plain | seconds |
| C2 | the same games; rake A = 5% capped at 1 bb (binds above 20 bb contested), rake B = 10%, no cap; arms P (trained without rake), R_A, R_B | 1, 4 and 10 million deals, one thread | exact NashConv in the raked game (method `exact-hu`); P enters it by `mwcli --translate` |
| C4 | cash-model charts, 6 and 8 seats, 5.18 tree rules | the library's stop rule, packed exploitability <= 0.002 bb | first-in, facing an open, a 3-bet, a 4-bet; flops |
| C5 | the 6-seat raked charts at 100 and 200 bb; the pot BTN Raise 2.5, BB Call 1.5 on 16 flops | each flop to 0.5% of the pot, at most 150 iterations | the rake a pot pays after the flop; the estimate against the solves |

ot-river has whole ranges and exact cards (1081 hands a seat); ot-turn whole ranges in the Ranked grouping; ot-flop
about 80 hands a seat, Ranked grouping. Units of C2: **points of the starting pot**, 100 × NashConv / 2 / pot0.

## 2. C3: the cost of the rake per deal

Ratio per seed = median raked seconds / median plain seconds. NOTICEABLE needed a ratio above 1.05 in all five seeds.

| | ratios, seeds 5201-5205 | median | plain seconds | raked seconds | verdict |
|---|---|---|---|---|---|
| ot-river | 0.985 0.967 0.995 1.000 1.011 | 0.995 | 11.71-13.24 | 11.79-12.76 | not noticeable |
| ot-turn | 0.989 0.976 1.034 1.018 0.982 | 0.989 | 18.75-20.10 | 18.78-20.66 | not noticeable |
| ot-flop | 0.951 1.024 0.976 0.976 0.986 | 0.976 | 51.33-57.73 | 49.53-55.90 | not noticeable |

Every median lies in 0.97 to 1.03, so by the rule the raked and plain arms of C2 train the same number of deals.

## 3. C2: training with the rake against training without it (the primary comparison)

### 3.1 The verdicts, 10,000,000 deals

NashConv in the raked game, range over the five seeds. C2a: R_X below P in all five seeds, and R_X at 10M below R_X
at 1M in all five. C2b: E = P minus R_X; LARGE above 0.5 in all five seeds, SMALL below 0.5 in all five,
otherwise UNRESOLVED.

| Game | Rake | R_X | P | C2a | E, five seeds | C2b | E[rake] a hand |
|---|---|---|---|---|---|---|---|
| **ot-river** | A | 0.345-0.350 | 0.646-0.662 | **HOLDS** | 0.303 0.312 0.299 0.307 0.302 | **SMALL** | 0.436-0.437 bb |
| **ot-river** | B | 0.315-0.328 | 1.320-1.337 | **HOLDS** | 1.008 1.016 1.004 1.019 0.997 | **LARGE** | 0.894-0.896 bb |
| ot-turn | A | 1.139-1.211 | 1.180-1.258 | holds | 0.076 0.089 0.012 0.057 0.011 | small | 0.532-0.533 bb |
| ot-turn | B | 1.022-1.105 | 1.862-1.941 | holds | 0.878 0.881 0.757 0.841 0.827 | large | 1.168-1.171 bb |
| ot-flop | A | 4.665-4.931 | 4.076-4.202 | **FAILS** | -0.476 -0.465 -0.714 -0.735 -0.593 | small by the letter (every E is negative) | 0.547-0.549 bb |
| ot-flop | B | 4.230-4.397 | 4.979-5.094 | holds | 0.700 0.814 0.749 0.670 0.740 | large | 1.265-1.269 bb |

The verdicts are read on ot-river, where C2a had to hold: it holds for both rakes. ot-turn and ot-flop are reported
beside it, with their floor (the R_X column) on top of the grouping error of those games. On ot-flop with rake A the
strategy trained without rake has the lower NashConv in the raked game, in all five seeds. Per cell, a verdict by
chance has probability 1/16 (about 1 of the 18 cells). C2 says nothing about preflop rake, no flop no drop, side pots
or straddles (C1 covers those), or about stacks other than 20 bb.

### 3.2 Beside the verdicts (descriptive)

NashConv in the raked game by budget, range over the seeds:

| Game | Rake | R_X 1M | R_X 4M | R_X 10M | P 1M | P 4M | P 10M |
|---|---|---|---|---|---|---|---|
| ot-river | A | 1.182-1.300 | 0.567-0.582 | 0.345-0.350 | 1.527-1.617 | 0.852-0.877 | 0.646-0.662 |
| ot-river | B | 1.107-1.192 | 0.521-0.553 | 0.315-0.328 | 1.990-2.075 | 1.426-1.468 | 1.320-1.337 |
| ot-turn | A | 1.333-1.449 | 1.126-1.288 | 1.139-1.211 | 1.464-1.585 | 1.216-1.320 | 1.180-1.258 |
| ot-turn | B | 1.259-1.391 | 1.081-1.174 | 1.022-1.105 | 2.020-2.202 | 1.832-1.946 | 1.862-1.941 |
| ot-flop | A | 8.581-8.830 | 5.440-5.724 | 4.665-4.931 | 7.710-8.218 | 4.907-5.066 | 4.076-4.202 |
| ot-flop | B | 7.663-8.071 | 4.988-5.213 | 4.230-4.397 | 7.276-7.723 | 5.529-5.635 | 4.979-5.094 |

Per seed: on ot-flop under rake B the plain strategy is lower at 1M in 5 of 5 seeds and the raked one at 4M in 5 of
5; under rake A the plain strategy stays lower at every budget, by 0.60-1.01 points at 1M, 0.46-0.76 at 4M and
0.46-0.73 at 10M. On ot-turn under rake A the raked strategy is lower at 4M in 3 of 5 seeds only. On the river with
rake B the plain strategy levels off after 4M (1.43-1.47, then 1.32-1.34) while the raked one keeps falling.

* **The reverse** (10M, in the game without rake, where P is the trained strategy): P 0.352-0.367 (river), 1.098-1.205
  (turn), 4.830-4.987 (flop); R_A 0.621-0.659, 1.780-1.884, 6.306-6.655; R_B 1.770-1.807, 3.412-3.680, 9.500-9.751.
* **What the cap removes** under rake A (R_A's expected rake with 5% and no cap, minus with the cap), 10M: 0.0219-0.0225 bb
  a hand (river), 0.077-0.079 (turn), 0.151-0.154 (flop).
* **Per seat** (10M, raked game, policy value of P minus that of R_X, bb): negative for both seats in every cell, from
  -0.001 to -0.006 (river A) to -0.09 to -0.12 (flop B): the plain strategies pay more rake.

### 3.3 Training seconds (plan C2: every training's seconds are reported)

Every C2 training ran on one thread, with the same number of deals in both arms (C3). The three games trained at the
same time, one process a game, on the 4-processor machine, beside the C5 flop solves (two processes, resumed at
17:19:18 when C3 ended: `measure/raw/c3-steps.txt`) and, for about five minutes, the unraked C4 charts (two at a time:
`c4/phase-unraked.log`), so these are wall times of a shared machine, not a controlled timing (C3 is the controlled
timing). Every training of every unit, seed by seed:
`validation/5.20/measure/c2-training-seconds.txt` (written after the measurement by `measure/c2seconds520.py` from
the 45 units in `measure/raw/c2-units.tar.gz`; 135 trainings, 2432 seconds in all). Range over the five seeds:

| Game | Deals | P, s | R_A, s | R_B, s | R_A / P | R_B / P |
|---|---|---|---|---|---|---|
| ot-river | 1M | 1.6-1.9 | 1.6-2.1 | 1.2-1.9 | 0.99-1.18 | 0.79-1.18 |
| ot-river | 4M | 6.4-7.2 | 7.1-7.8 | 6.4-7.0 | 1.01-1.22 | 0.89-1.03 |
| ot-river | 10M | 16.9-30.1 | 16.8-28.3 | 17.1-28.2 | 0.92-0.99 | 0.94-1.37 |
| ot-turn | 1M | 2.6-3.0 | 2.6-3.3 | 2.6-3.1 | 0.88-1.14 | 0.92-1.18 |
| ot-turn | 4M | 10.6-11.3 | 10.2-12.0 | 10.7-11.9 | 0.94-1.14 | 0.97-1.08 |
| ot-turn | 10M | 24.7-41.7 | 24.7-37.2 | 25.5-44.7 | 0.70-1.38 | 0.63-1.66 |
| ot-flop | 1M | 6.6-7.7 | 6.7-7.3 | 6.8-7.7 | 0.88-1.03 | 0.90-1.14 |
| ot-flop | 4M | 28.0-56.8 | 28.0-38.5 | 20.2-38.2 | 0.68-1.09 | 0.55-1.37 |
| ot-flop | 10M | 49.8-53.9 | 49.3-54.2 | 49.3-51.9 | 0.98-1.05 | 0.96-1.00 |

The wide ranges (ot-river and ot-turn at 10M, ot-flop at 4M) all come from units that ended between 17:25 and 17:32
(file times in `measure/raw/c2-units.tar.gz`), while the unraked C4 charts were solved beside them; the units that
ended before 17:25, with the three games and C5 running, are narrow in seconds (no column more than 1.9 s apart), and
so is ot-flop at 10M after 17:31. Their ratios are not narrow: the short trainings vary by up to 55% (ot-river 1M R_B
1.24-1.92 s), so their ratios run from 0.79 to 1.22. All of this is the load of a shared machine, in both
directions, not a cost of the rake, which C3 measured alone on one processor.

## 4. Diagnostics after the measurement (not plan rules; they change no verdict)

### 4.1 Why the plain strategy won on ot-flop with rake A

`validation/5.20/diagnostics/flop`. NashConv; ot-flop in points of the pot, `rg-hu-flop` (a raked flop game with exact
cards that the independent checker can enumerate) in chips.

| Run | Deals | R_A in A | P in A | P in its own game |
|---|---|---|---|---|
| ot-flop, exact cards, seeds 5201-5203 | 10M | 20.30-20.37 | 18.88-19.18 | |
| rg-hu-flop, seeds 5201-5203 | 1M | 2.855-2.863 | 2.781-2.787 | 3.062-3.069 |
| rg-hu-flop, seeds 5201-5203 | 10M | 0.751-0.768 | 0.679-0.688 | 0.793-0.803 |
| rg-hu-flop, one seed, counter-based streams | 10M | 0.767 | 0.681 | 0.792 |
| the same, continued (+30M) | 40M | 0.329 | 0.313 | 0.345 |
| the same, continued (+100M) | 140M | **0.170** | 0.200 | 0.181 |
| the same, continued (+300M) | 440M | **0.097** | 0.155 | 0.102 |

Each step continues the previous state (mwcli adds the deals it is given), so the column Deals is the total. An
earlier draft of this report labelled these points 30M, 100M and 300M (the deals of each step) and said the last one
was not reached; the release audit found both wrong: the last step finished, after the summary had first been copied
(`diagnostics/flop/rghuflop-long-summary.txt`, now the complete record).

And the independent best response (`tools/independent_br48.py`) agrees with method exact on `rg-hu-flop` with rake A
and B within 4.3e-16 (the cap binds with probability 0.32 under A). So: the evaluation is right; the result is not an
effect of the grouping (exact cards point the same way); and trained long enough, the raked strategy is the lower one
on `rg-hu-flop` (140M and 440M deals, one seed), while the plain strategy's NashConv in the raked game stays above
its NashConv in its own game (0.200 against 0.181 at 140M, 0.155 against 0.102 at 440M).
My reading: raked training converges more slowly on flop games. A raked game is general-sum; no convergence
guarantee covers it.

### 4.2 Why C1(d) failed: the cores drift apart in both games

`validation/5.20/diagnostics/c1d`: exploitability of the JavaScript core and of wasm-simd at 1 to 100 iterations, the
four presets, tree fast, unraked and with rake 5% capped at 1 bb. Absolute difference, points of the pot:

| Preset | without rake: 1 it. | largest | 100 it. | with rake: 1 it. | largest | 100 it. |
|---|---|---|---|---|---|---|
| Ks7d2c | 1.1e-5 | 0.015 (30) | 2.95e-3 | 6.7e-5 | 0.281 (30) | 2.05e-3 |
| Qh8s4d | 1.1e-5 | 0.125 (5) | **3.40e-4** | 2.8e-5 | 0.466 (5) | **5.57e-3** |
| Jc9c3h | 6.4e-6 | 0.159 (5) | 5.72e-3 | 2.0e-6 | 0.018 (30) | 1.21e-4 |
| Td6s5s | 2.3e-6 | 0.051 (20) | 3.81e-3 | 7.4e-6 | 0.074 (10) | 1.72e-3 |

The cores start equal to within 7e-5 (2.0e-6 to 6.7e-5 after one iteration) and drift apart with or without rake. The rule's bound used the unraked difference
at exactly 100 iterations, which happened to be small on Qh8s4d. My reading: single against double precision,
amplified by the iterations. The drift appears without rake too, so its size at 100 iterations is no evidence of a
raked-path defect; but the largest raked difference is larger than the unraked one on three presets (Ks7d2c 0.281
against 0.015, Qh8s4d 0.466 against 0.125, Td6s5s 0.074 against 0.051) and smaller on Jc9c3h (0.018 against 0.159),
so the table does not show that the rake path adds nothing. The native solver against JavaScript (the failure on
Jc9c3h) was not traced this way.

## 5. C4: how the charts change

Every chart compared reached packed exploitability <= 0.002 bb (0.00149 to 0.00199). For each comparison one chart was
solved again with twice the iterations; the largest move between the two (0.44 to 0.94 points over 35 to 53
statistics) is the noise. A difference is a **change** if it is at least 2 points and larger than that. Rows that are
zero by construction (first-in all-ins at these depths, limps but the small blind's, limps in straddled charts,
four-way flops) are not compared. The changes below are counted over the statistics the plan lists (first-in raise,
limp and all-in; facing an open: call and 3-bet; the opener facing a 3-bet: call and 4-bet; the 5-bet; the share of
flops seen three-way): `c4/c4-plan-statistics.txt`, every change with its two values.

| Comparison | 6 seats: noise, changes | 8 seats: noise, changes |
|---|---|---|
| (i) no ante against a 0.1 bb ante, 100 bb, no rake | 0.44, **15** | 0.94, **26** |
| (ii) rake 5% capped at 3 bb against none, 100 bb | 0.55, **15** | 0.88, **18** |
| (ii) the same, 200 bb | 0.69, **18** | 0.77, **19** |
| (iii) straddle against none, 100 bb, raked | 0.79, **14** | 0.50, **21** |
| (iv) depth, raked: 100 to 150 / 150 to 200 / 200 to 250 bb | **10 / 8 / 2** | **11 / 8 / 6** |

`c4/c4-summary.txt` (the comparison tool) also compares three statistics the plan does not list: the 3-bettor's call
of a 4-bet, the share of flops seen heads-up, and the share of flops without an all-in. They are description, not part
of the rule. An earlier draft of this report counted them too (19/32, 19/24, 24/26, 19/28, 14/9/4 and 18/12/8); the
release audit found that, and `c4/c4recount520.py` counts again over the plan's list only, from the same summary.
Every noise value is below 2 points (two of them, 0.88, come from an added statistic), so the threshold is 2 points in
every comparison with or without the added statistics, and no row's change depends on them. In the next table the
rows "3-bettor facing a 4-bet: call" and "flops without an all-in" are such description.

What each option does, 8 seats, 100 bb (frequencies in percent; with, then without):

| | (i) no ante / ante | (ii) rake / none | (iii) straddle / none |
|---|---|---|---|
| first in: raise UTG | 10.5 / 13.5 | 10.4 / 10.5 | (the straddler) / 10.4 |
| first in: raise HJ | 19.2 / 23.6 | 18.5 / 19.2 | 20.6 / 18.5 |
| first in: raise BTN | 39.9 / 50.3 | 40.4 / 39.9 | 34.1 / 40.4 |
| first in: raise SB | 29.4 / 27.8 | 38.9 / 29.4 | 33.4 / 38.9 |
| first in: limp SB | 37.0 / 53.0 | 19.1 / 37.0 | (no limps) / 19.1 |
| facing an open: call BB | 18.0 / 26.7 | 14.9 / 18.0 | 5.4 / 14.9 |
| opener facing a 3-bet: call CO | 37.3 / 46.4 | 23.8 / 37.3 | 27.1 / 23.8 |
| opener facing a 3-bet: 4-bet CO | 16.5 / 18.6 | 19.2 / 16.5 | 20.5 / 19.2 |
| 3-bettor facing a 4-bet: call BTN | 63.6 / 69.8 | 54.2 / 63.6 | 42.8 / 54.2 |
| 3-bettor facing a 4-bet: 5-bet BTN | 14.4 / 14.1 | 16.5 / 14.4 | 0.0 / 16.5 |
| 3-bettor facing a 4-bet: call SB | 27.6 / 29.2 | 27.9 / 27.6 | 49.7 / 27.9 |
| flops without an all-in | 31.8 / 44.4 | 23.1 / 31.8 | 27.4 / 23.1 |

Six seats move the same way (`c4-summary.txt`). In words: **without the ante** every position opens tighter (the
button by 8.7 points with 6 seats, 10.4 with 8), the small blind limps less and the big blind calls less. **The rake**
moves the small blind from limping to raising, makes the big blind call an open less, and makes the opener answer a
3-bet with fewer calls and more 4-bets; first-in raises before the blinds move by less than 2 points. At 200 bb the
same pattern holds (8 seats: small blind raise 25.8 / 19.3, limp 33.8 / 47.2; opener's call of a 3-bet from the cutoff
20.2 / 33.7). **The straddle** (compared by seat label, the straddler's rows apart) makes the button open less and the
big blind call much less; facing a 4-bet the blinds call about half the time, and a 3-bettor from MP to the button
never 5-bets (about 16 to 17% without the straddle). These are properties of the model's straddled tree, which nothing
has checked.

How the library charts change with depth (raked; 8 seats, and 6 seats in brackets where they differ by 1 point or more):

| | 100 bb | 150 bb | 200 bb | 250 bb |
|---|---|---|---|---|
| first in: raise CO | 24.7 | 24.7 | 25.1 | 25.4 |
| first in: raise BTN | 40.4 | 39.4 | 41.7 | 41.9 |
| first in: raise SB | 38.9 | 30.1 | 25.8 | 24.8 |
| first in: limp SB | 19.1 | 28.0 (29.2) | 33.8 | 34.8 |
| facing an open: call BB | 14.9 (17.0) | 12.3 (13.7) | 12.5 (14.0) | 12.5 (14.1) |
| opener facing a 3-bet: call CO | 23.8 | 21.8 | 20.2 | 18.7 |
| 3-bettor facing a 4-bet: call SB | 27.9 | 47.1 | 43.1 | 44.0 |
| 3-bettor facing a 4-bet: 5-bet SB | 0.0 | 16.5 | 17.4 | 16.2 |
| flops without an all-in | 23.1 | 22.2 | 23.3 | 23.4 |

The largest step is 100 to 150 bb, mostly the small blind; after it the charts settle (6 changes from 200 to 250 bb
with 8 seats, 2 with 6).

## 6. C5: the chart model at depth

| | 100 bb | 200 bb |
|---|---|---|
| The chart that gives the ranges (6 seats, rake 5% capped at 3 bb, growth 1) | 1000 iterations, packed 0.00162 bb | 1250, 0.00169 bb |
| Flops (`EM.flopSubset(16)`), tree C5 (the Cash deep preset) | 16 | 16 |
| Iterations a flop; all reached 0.5% of the pot | 90 to 120 | 110 to 150 |
| Processor hours of the flop solves | 4.4 | 5.8 |
| E[R] on the 5.5 bb flop pot, flop-weighted (single flops) | 0.669 bb (0.572-0.754) | 0.665 bb (0.579-0.742) |
| **g = E[R] / (rate × pot)** | **2.432** | **2.419** |
| g over the even / odd flops | 2.384 / 2.493 | 2.381 / 2.468 |
| a1, realization: estimate against solved shares | 8.47 points | 8.88 points |
| a2, the rake: in-sample / flop by flop / with the rounded table | 0.00 / 0.88 / 0.16 | 0.00 / 0.76 / 0.10 |
| a3, value after rake, the chart's heads-up form against the solves | 7.43 points | 7.78 points |

**(b) The growth factor.** Unrounded: 2.432 (100 bb), 2.425 (150, interpolated in log S), 2.419 (200), 2.415 (250,
extrapolated, untested). Rounded to 0.1, the table is **2.4 at every depth**; the 100 bb value applies below 100 bb.
The two halves are not independent evidence: as in 5.19, the list of 16 flops has five pairs of near-identical flops
next to each other (Ks9h8d and Ks9h8s, and so on), so each half holds one of each pair and their agreement overstates
how stable g is. The flop-by-flop spread of E[R] (0.57 to 0.75 bb) is the better picture.

**(a) Descriptive, no verdict.** The plan set no consequence. 5.19 has two figures for the estimate: 4.9 points of the pot
(25 bb, with an ante, one pot against a 32-flop reference), and 12.78 points at 25 bb and 12.54 at 100 bb (the
button-versus-big-blind pot against four held-out flop solves; `validation/5.19/charts/s25` and `s100/heldout-4.json`).
a1 here is 3.6 and 4.0 points above the first and 3.7 to 4.3 below the second, each measured differently (other
flops, other ranges, an ante; 16 flops have noise of their own), so neither comparison is interpreted.
`pf520.js distances` prints the second beside a1 when `validation/5.19` is present: `c5/distances-100-with-5.19.log`
and `distances-200-with-5.19.log` (run from this tree on the shipped flop solves; every other line is the same as in
`distances-100.log` and `distances-200.log`, which were made from a copy of the source without `validation/5.19`). I
draw nothing from it beyond: at 100 and 200 bb, without an ante, the estimate's hand values are of the order of 8 to 9
points of the pot from flop solves of this pot.

## 7. D: the library

A cash chart ships only if its packed exploitability is at most 0.002 bb and it loads to its recorded value. The
library's charts are the raked charts of C4 (iv): packed exploitability 8x100 0.00176, 8x150 0.00183, 8x200 0.00149, 8x250 0.00169, 6x100 0.00163, 6x150 0.00184, 6x200 0.00188, 6x250 0.00199 bb per hand (seats x depth), each at most 0.002 and each loading to its recorded value.

## 8. Amendments

None to plan.json. I narrowed B0(d) after stamping (the GPU emulator's flop spots were not run; its turn spots were,
and were identical: VALIDATION-5.20.md, section 2); this is recorded here and is not an amendment of plan.json. The
diagnostics of section 4 were run after the measurement, are not plan rules, and are reported as such.

Corrections after the release audit (before delivery; no rule changed, no measurement repeated): the C4 counts now use
only the statistics the plan lists (section 5); the C2 training seconds, which the plan requires and the first draft
left out, are in section 3.3; the long `rg-hu-flop` run is labelled by its total deals, and its last point, which had
finished, is included (section 4.1).
