# EightMax 5.27: convergence and measurements

Build `d3f1902d4b844639` (the measurements ran on the programs of the unreleased candidate `5e8657078da5bc04`, whose engine, interface and measurement tools are the same bytes; VALIDATION-5.27.md, section 4). Every rule below was written before its measurement, in `plan-5.27.json`. Its four
amendments each say when they were written:
1. Timing for R14_3: calibrated seconds, not measured seconds.
2. Pooling of the item 12 target over flops.
3. The limped pot of item 11: two solves at a time, here and in the PC kit.
4. The limped pot again: a solve needs about 7 GB, so the PC kit runs one at a time, and the verdict waits for the PC.

All measurements ran on the development machine (4 logical processors, 16 GB), mostly beside one another.
Comparisons that need equal time use a calibration with everything else paused. Values in "points of the pot" are
percentages of the flop pot.

The verdicts that **wait for your PC** are collected in section 6.

## 1. Item 11: the rake growth factor

**The rules.** These were written before measuring (`plan-5.27.json`, item 11).
* **The measure:** g = E[R] / (rate × P), the rake a pot pays after the flop over 5% of the flop pot, as defined in
  5.20 C5(b).
* **The solves:** the C5 tree, the 5.20 stop rule (0.5% of the pot or 150 iterations) and the 16 flops of
  `EM.flopSubset(16)`, the same flops as the reference.
* **The interval:** 95%, from a cluster bootstrap over 11 rank clusters (4,000 resamples, seed 5270011).
* **R11, against the table value 2.4:**
  * CONSISTENT if the interval lies within [2.2, 2.6];
  * DIFFERS if it does not meet [2.2, 2.6];
  * UNRESOLVED otherwise.

**Gate G0: HOLDS.** The 5.20 reference chart and its first flop, AsTh6d, were solved again with the 5.27 tools. They
give the same fingerprint and the same E[R], 0.6039090109487781, a difference of 0. The 5.20 reference is therefore
reused (`validation/5.27/c11/g0.txt`).

| Pot | Flop pot | E[R] (bb) | g | 95% interval | R11 | g / g of ref100 | Table rake (bb) |
|---|---:|---:|---:|---|---|---|---:|
| ref100: 6 seats, 100 bb, BTN 2.5, BB call (5.20) | 5.5 | 0.669 | 2.432 | [2.323, 2.551] | reference (inside the band) | 1 | 0.66 |
| threeBet: 6 seats, 100 bb, BTN 2.5, SB 3-bet 10, BTN call | 21 | 1.949 | **1.856** | [1.825, 1.883] | **DIFFERS** | 0.763 [0.736, 0.790] | 2.52 |
| limped: 6 seats, 100 bb, SB limp, BB check | 2 | — | — | — | **WAITS FOR THE PC** | — | 0.24 |
| eightSeats: 8 seats, 100 bb, BTN 2.5, BB call | 5.5 | 0.669 | 2.433 | [2.323, 2.551] | **CONSISTENT** | 1.000 [0.999, 1.002] | 0.66 |
| depth150: 6 seats, 150 bb, BTN 2.5, BB call | 5.5 | 0.664 | 2.414 | [2.311, 2.549] | **CONSISTENT** | 0.993 [0.974, 1.012] | 0.66 |
| depth250: 6 seats, 250 bb, BTN 2.5, BB call | 5.5 | 0.668 | 2.428 | [2.323, 2.544] | **CONSISTENT** | 0.998 [0.986, 1.007] | 0.66 |

The table rake is what the library charges after the flop, 2.4 × 5% × the flop pot. The cap of 3 bb does not bind in
the chart model at any of these pots. The records are in `c11/growth.json` and `c11/studies/`.

**Notes on the solves.**
* Every flop of every pot stopped at 0.5% of the pot, except three flops at 250 bb (AsTh6d, As8h3s, Ks9h8d), which
  stopped at the 150-iteration limit above 0.5%, as the 5.20 rule allows.
* The 8-seat pot's E[R] equals the 6-seat pot's to within 0.01%, so I checked it before relying on it. Its chart is a
  separate solve (`c11/chart8-100-g1.json`): none of its 16 flop fingerprints is shared with ref100, and the ranges
  reaching the flop differ by up to 0.127 in reach. The two button-versus-big-blind ranges are nearly the same once
  the earlier seats have folded, so near-equal postflop rake is what one would expect.
* **The limped pot: its verdict WAITS FOR THE PC** (amendments 3 and 4). Its flop solves have wide ranges on both sides
  (about 1,130 × 1,110 hands) and need about 7 GB each. Two at a time were killed twice by the 14.3 GB memory limit of
  this machine. One at a time, the remaining 13 flops would take about 13 to 16 hours more. Three flops were solved,
  and all three stopped at the 150-iteration limit, at 0.68% to 0.92% of the pot. As a description only (three
  flops, no interval, not a verdict), g per flop, with the reference pot on the same flop in brackets:
  * AsQh6s 2.31 (2.16);
  * As8h3s 2.67 (2.08);
  * Ks9h8d 2.32 (2.26).

  The flops are in `c11/studies/limped/`.

**What it means.**
* **For the button-versus-big-blind pot**, the measured growth factor is 2.4 within the band at 6 and 8 seats, and at
  100, 150 and 250 bb.
* **For the 3-bet pot** it is 1.86, so the library overcharges the rake after the flop by about 0.57 bb. That is 2.7
  points of a 21 bb pot.
* **Why the 3-bet pot differs:** this was not measured. A likely reason is the lower ratio of stack to pot (90 bb
  behind a 21 bb pot): more hands end early, and the pot grows less relative to its size at the flop.
* **The library is not changed by item 11.** A growth factor that depends on the kind of pot would be a new chart
  model with its own identifier and a new library. That is a decision for you, with these values.

## 2. Item 12: the postflop estimate at cash depth

**The rules.** Pot: 6 seats, 100 bb, 'BTN Raise 2.5, BB Call' of the 5.20 C5 chart, rake 5% capped at 3 bb. Target:
the solved share with the rake taken out, u / (1 − E[R]/P), pooled over flops by the class denominators (amendment 2).
Flops: the 164 flops of 5.26 (fit A, fit B, held out H).
* **P0:** at the 5.18 parameters, the family must equal the chart's estimate to 1e-9.
* **R12_1:** the R8_1 rule of 5.26 on the 64 held-out flops.

**P0: PASS.** Over 338 classes the largest difference is 1.67e-16 (`validation/5.27/c12-pipeline/check-P0.json`).

**The pipeline on two flops: it runs end to end** (`c12-pipeline/pipe.log`). The two flops are the first two of set
A, JhJsTd and Qs4h2h, and they were used as A, B and H at once. Each solve took about 1,200 s here and stopped at 90
iterations, at 0.46% and 0.48% of the pot. The rake taken was 0.66 bb on each flop. Fit A, fit B and the comparison all
ran. The comparison's "PASS" only shows that the code runs, because the flops are judged against themselves. **That is
not a verdict.**

**R12_1 WAITS FOR THE PC.** About 164 × 1,200 s of solving is out of reach here: 55 hours on one solve, or more than 18
hours at three at a time on this 4-processor machine. `Run 5.27 cash checks on this PC.bat` runs the 164 flops, 6 at a
time. No cash chart changes in 5.27 either way.

## 3. Item 13: straddled charts

### 3 a. A straddled chart against a solve

**The rule (R13a).** The chart is 6 seats, 100 bb, rake 5% capped at 3 bb, growth 1, with a straddle
(`c11/chart6-100-g1-straddle.json`). Its most frequent heads-up pot without an all-in is "BB Raise 5, UTG Call": the
big blind raises the straddle to 5 bb, the straddler calls, and the flop pot is 10.5 bb with 95 bb behind. That pot was
solved on the same 16 flops.
* The comparison is D = a1(straddled) − a1(ref100), where a1 is the estimate's realization error of 5.20 C5(a), in
  points of the pot.
* The interval comes from the cluster bootstrap (seed 5270031).
* WORSE if the lower bound is above 1 point; NOT WORSE if the upper bound is at most 1 point; UNRESOLVED otherwise.

**Result: UNRESOLVED.** a1 is 6.68 points for the straddled pot and 8.47 for ref100, the 5.20 value reproduced
exactly. D = −1.79, with a 95% interval of [−3.63, 3.26] (`c11/straddle-a1.json`). The point estimate is in favour of
the straddled pot, but 16 flops cannot rule out it being up to 3.3 points worse. Descriptive: the straddled pot's
growth factor is 2.30 (E[R] 1.206 bb).

### 3 b. What "nobody limps a straddled pot" costs

**The rule (R13b).** S0 is the library's straddled chart (`cash-5.20-v1`: the blinds cannot limp). S1 is the same
chart with model `cash-5.27-sl-v1`, where the small and big blinds may limp. Both are solved to the library's stop
rule. The cost is the exploitability of S0's strategy placed in S1's tree, minus S0's own exploitability. Per seat
count:
* NEGLIGIBLE: at most 0.002 bb a hand;
* MATERIAL: above 0.01 bb a hand;
* SMALL: otherwise.

| Seats | S0 (own tree) | S1 | S0 in S1's tree | Cost, bb a hand | R13b |
|---|---:|---:|---:|---:|---|
| 6 | 0.00165 | 0.00186 | 0.00466 | **0.00301** | **SMALL** |
| 8 | 0.00160 | 0.00183 | 0.00368 | **0.00208** | **SMALL** |

These are packed exploitabilities in bb a hand (`validation/5.27/c13b/`).

**How S1 plays (descriptive).**
* When everyone folds to it, the small blind never limps: it folds 67% and raises to 6 bb 33%.
* When everyone folds to it, the big blind (the straddle is UTG's) calls the straddle 16% of the time: "Limp" here
  means completing to 2 bb. It folds 38% and raises 46%.
* After a small-blind limp, which S1 never makes, the big blind's line is 22% limp, 52% fold and 26% raise.

The 8-seat chart is almost the same.

**What it means.** Both costs are above the library's tolerance of 0.002 bb a hand and far below 1 bb per 100 hands.
Nearly all of the cost comes from the big blind's right to call the straddle, not from the small blind. The 8-seat
value, 0.00208, is barely above 0.002. Each exploitability has its own stop-rule residual of up to 0.002, and the cost
is a difference of two of them, so the 8-seat verdict is close to NEGLIGIBLE and is not robust. The library is not
changed; whether straddled charts should let the big blind complete is a decision for you.

## 4. Item 14: raked flop convergence, five seeds, both trainers

**The rules.** These were written before measuring (`plan-5.27.json`, item 14; amendment 1).
* **The game:** `rg-hu-flop`, the raked heads-up flop game of 5.20, with exact cards and rake A (5% capped at 1 bb).
* **The arms:** R is trained with rake; P is trained without it and translated into the raked game.
* **The runs:** seeds 5201 to 5205, one thread each, at rungs of 10M, 40M, 140M and 440M deals. Each rung continues
  the previous state. Values are NashConv in chips in the raked game.
* **R14_1:** per trainer and rung, RAKED BETTER if R < P-in-raked in all five seeds, PLAIN BETTER if R > P-in-raked in
  all five, MIXED otherwise.
* **R14_2:** the budget is the smallest rung from which every larger measured rung is RAKED BETTER.
* **R14_3:** rbes against default at equal training time, using a calibration on one idle machine.

The development machine ran every rung of the default trainer and the 10M and 40M rungs of rbes
(`validation/5.27/c14/`, `rungs.json`).

**Gate G14: HOLDS.** Seed 5201 with the default trainer reproduces the printed 5.20 values exactly at 10M and 40M
(0.76747, 0.68119, 0.79246 and 0.32921, 0.31337, 0.34486). It also reproduces 140M and 440M: 0.16957, 0.19996,
0.18104 and 0.09668, 0.15491, 0.10246.

**R14_1 and R14_2.** The table gives the range over the five seeds.

| Trainer | Deals | R (raked, in raked game) | P in raked game | P in own game | R14_1 |
|---|---:|---|---|---|---|
| default | 10M | 0.7548 – 0.7760 | 0.6798 – 0.6857 | 0.7925 – 0.8069 | **PLAIN BETTER** |
| default | 40M | 0.3262 – 0.3292 | 0.3111 – 0.3134 | 0.3431 – 0.3475 | **PLAIN BETTER** |
| default | 140M | 0.1690 – 0.1715 | 0.1982 – 0.2003 | 0.1797 – 0.1810 | **RAKED BETTER** |
| default | 440M | 0.0958 – 0.0967 | 0.1546 – 0.1549 | 0.1014 – 0.1026 | **RAKED BETTER** |
| rbes | 10M | 0.1922 – 0.1996 | 0.2177 – 0.2211 | 0.2033 – 0.2091 | **RAKED BETTER** |
| rbes | 40M | 0.0874 – 0.0893 | 0.1544 – 0.1564 | 0.0917 – 0.0930 | **RAKED BETTER** |
| rbes | 140M, 440M | waits for the PC | | | |

* **Default trainer, R14_2: a raked flop needs 140M deals.** Below that, training without rake and translating is
  better in every seed. From 140M on, training with rake is better in every seed. This is the measured answer to the
  5.20 question on five seeds.
* **rbes, R14_2: 10M deals on what is measured here.** That is provisional: rbes is measured only to 40M, and the
  140M and 440M rungs wait for the PC.

**R14_3: rbes against default at equal time.** Amendment 1 sets the time as deals times seconds per deal, calibrated on
this machine with every other job paused: 2,000,000 deals of each, seed 5201 (`c14/calibration.json`). The raked arm
takes 8.99 µs a deal with default and 31.31 µs a deal with rbes, so rbes costs about 3.5 times as much per deal.

* **At the time of default's 40M rung (360 s): rbes LOWER** in all five seeds. Rbes, interpolated in log-log
  between its 10M and 40M rungs, is at 0.178 – 0.184, against 0.326 – 0.329 for default.
* **At default's 10M rung (90 s):** not reached, because rbes's first rung (313 s) comes later. At equal deals, rbes
  is LOWER.
* **At default's 140M rung (1,259 s):** not reached here, because rbes's 40M rung ends at 1,252 s. **It waits for the
  PC, and so do all R14_3 values beyond 40M.**
* **Descriptive, not a verdict:** in every seed, rbes at 40M deals (about 1,250 s calibrated) is already below
  default at 440M deals (about 3,960 s calibrated): 0.087 – 0.089 against 0.096 – 0.097.

**What it means.**
* With the default trainer, training a raked flop with its rake pays only after about 140M deals. Below that, the
  plain strategy translated into the raked game is the better one.
* The plain strategy stops improving at about 0.155 chips in the raked game, whatever the trainer. Training with rake
  goes below that.
* Rbes gets there sooner in deals and in time.
* The rungs here ran beside other jobs, so their measured seconds (`summary.txt`) are reported but are not evidence
  of equal time. The jobs were also paused for 2.5 minutes during the calibration (`c14/calibration-pause.txt`).

## 5. Item 15: raked heads-up solves at full precision

**The rules.** These were written before measuring (`plan-5.27.json`, item 15). With rake the game is not
constant-sum, so the intervals of A1 of 5.21 do not apply.
* **A1r** is a theorem: no best response is below the policy's value.
* **A2** and **A3** are as in 5.21.
* **A4** is empirical: at 1,000 iterations, every pair of cores agrees on v₀, v₁ and the rake taken to within 0.5
  points of the pot.

The test covered the four presets of 5.20 C1(d), two rakes (A: 5% capped at 1 bb; B: 10% with no cap) and nine cores:
js, simd, scalar, js64, js64p, native with 1 and 4 threads, and the Windows `EightMax.exe` under Wine with 1 and 4
threads.

**Result: all 8 of 8 agree** (`validation/5.27/c15/hu527.json`).
* **A1r** holds at every core, checkpoint and player.
* **A2:** the largest |own − double| is 7.1e-5 points.
* **A3:** the double exploitability at 1,000 iterations is between 0.0024 and 0.0114 points.
* **A4:** the largest difference between cores is 0.0021 points in v₀, 0.0013 in v₁ and 0.0034 in E[R] (rake B,
  Qh8s4d).
* **Trusted core:** js (|own − double| = 0).

**Caveat.** The two Wine cores ran the 5.26 `EightMax.exe`, because the harness started before the 5.27 build. The
heads-up solver is unchanged in 5.27: B0 (d) shows 12 of 12 identical across 5.26 and 5.27 on all four cores.

## 6. What waits for your PC

`Run 5.27 cash checks on this PC.bat` (WINDOWS-TESTS-5.27.md) runs these verdicts. **None of this release depends
on them.**

| Verdict | What runs | Why not here |
|---|---|---|
| Item 12, R12_1 | 164 flop solves of the 100 bb button-versus-big-blind pot with rake, 6 at a time, then the fits and the held-out comparison | about 55 hours on one solve here (1,200 s a flop beside other jobs, 400 s with the machine nearly free) |
| Item 14, R14_1 and R14_2 for rbes at 140M and 440M; R14_3 beyond default's 40M rung | rbes, seeds 5201 to 5205, to 440M deals, after a calibration on the idle PC (R14_3 then uses the PC's calibration for both trainers, amendment 1) | about 4 hours a seed and arm on one thread here |
| Item 11, R11 for the limped pot | the limped pot on the 16 flops, ONE solve at a time, after item 12 (amendment 4) | a solve needs about 7 GB; two at a time were killed by the memory limit here, and one at a time would take another 13 to 16 hours |

**The kit in quick form ran end to end here** (`validation/5.27/pc-quick/`, 7 minutes):
* the calibration;
* rbes at 0.5M and 1M deals;
* P0;
* one flop solve. Its E[R] equals the pipeline check's to every printed digit, 0.6612 bb on JhJsTd.

The hosted Windows runner ran it as well (WINDOWS-CI-5.27.md).
