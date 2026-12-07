# EightMax 5.30, item 12: extending fixed-set values to other pots (a proposal; nothing is built)

This file is written because item 11 passed (CONVERGENCE-5.30.md). It is a proposal only:
* no chart, chart model, chart library or correction table is made in 5.30;
* the 5.18 charts stay first.

Every rule below would be written into a 5.31 plan and committed before anything is measured. No percentage of GTO
is stated.

## What item 11 supports, and what it does not

**Supported:** on one pot (six-max 25 bb, BTN opens 2 bb, BB calls), the values from either fixed set of 64 flops are
nearer a 164-flop random reference than the 5.18 estimate:
* MSE 13.7 and 12.6 points², against 28.5 for the estimate;
* both bootstrap lower bounds are above zero.

**Not supported:**
* **Any other pot.** On exact equity the sets are no better than a typical random set on the BB pots against UTG, HJ
  and CO, and worse on UTG against the SB (CONVERGENCE-5.30.md, generality).
* **Trusting the twin agreement on its own.** The two sets share most of their error: the correlation of their errors
  is 0.92 on exact equity. They agree partly because they make the same mistakes.
* **Any chart.** No values have been put into one.

## 1. Which pots

**Stage A: the eight heads-up pots of six-max 25 bb** with the largest share of deals in chart E, the pots of the
generality check. Together they hold about 32% of all deals in that chart.

| Pot | Share of deals | Status |
|---|---|---|
| SB Limp, BB Check | 9.9% | to solve |
| BTN Raise 2, BB Call 1 | 5.5% | done in 5.30 (item 11 passed) |
| CO Raise 2, BB Call 1 | 4.9% | to solve |
| HJ Raise 2, BB Call 1 | 4.6% | to solve |
| UTG Raise 2, BB Call 1 | 3.9% | to solve |
| SB Limp, BB Raise 3, SB Call 2 | 1.8% | to solve |
| SB Raise 3, BB Call 2 | 1.0% | to solve |
| UTG Raise 2, SB Call 1.5 | 0.7% | to solve; the sets do worst here on exact equity |

**Stage B: the other charts** (six-max 40 bb, eight-max 25 bb and 40 bb). Each chart's own most frequent heads-up pots
are picked by the same rule. Each is taken only after six-max 25 bb has been through every rule below. Three-way pots
are out: their values come from a different method (5.29).

## 2. The fixed set, reused for every pot

**Proposed default: `flopset-5.30-v1` unchanged.**
* Set 1 and set 2 are both solved on every pot. Each pot's values are the plain average of the two share tables,
  ū = (u1 + u2) / 2.
* For any target x, MSE(ū, x) ≤ (MSE(u1, x) + MSE(u2, x)) / 2, because squared error is convex. So the average is at
  least as near the reference as the two sets are on average.
* The average does not remove the error the two sets share.
* The same set serves every pot. Its flops were chosen from exact equity against a random hand, not from any pot's
  ranges, so nothing in it is fitted to one pot.

**Recommended first step (Stage 0, the development machine only, about 2 hours):** a new set rule `flopset-5.31-v1`
aimed at the two known faults of 5.30:
* **no paired flops:** paired flops are 17% of all flops, and no set of any size held one;
* **too much ace-high weight.**

The rule would be the same k-medoids run inside texture strata: paired, monotone, two-tone and rainbow, each stratum
keeping its share of the weight. It gets its own identifier and goes through item 10 (exact, a few minutes) and item
11 (128 solves, about 75 minutes) again, under the same rules. The plan would fix in advance:
* `flopset-5.31-v1` is used if it passes item 11 **and** its exact E at the benchmark pot is below that of
  `flopset-5.30-v1` (1.26 / 1.35);
* otherwise `flopset-5.30-v1` is used.

Neither choice depends on any Stage A solve.

## 3. The solving budget and the runtime on your PC

For each Stage A pot that is not yet solved:
* 64 flops of set 1 and 64 of set 2, for the values;
* the 164 reference flops of 5.26, solved at that pot's ranges, for its own V11 test.

That is 292 solves a pot. The reference flops are outside both pools for every pot, so they stay independent of the sets.

| | Solves |
|---|---|
| Stage A, 7 pots | 2,044 |
| a second round (section 4), if needed: set 1 and set 2 on each of the 8 pots whose ranges move | up to 1,024 |

**Runtime: not measured on your PC.**
* **On the development machine,** a solve of the benchmark pot took 86 to 131 s on average (3 at a time, 4
  processors). Pots with wider ranges, such as the limped pots, have more hands per solve and will take longer.
* **The estimate for your PC:** at 6 solves at a time and 100 to 200 s a solve, Stage A is about **10 to 19 hours**.
* **How it would run:** as a resumable launcher, at most 6 flop solves at a time, inside the thread limit of 5.28. It
  measures its first 6 solves and prints an estimate for the rest. It sends back one results zip, with the raw num and
  den of every solve, so that every verdict is recomputed here from the raw files.
* **The second round** would be about 5 to 10 hours more.
* **Stage 0 and the chart solves** run on the development machine.

## 4. How the values would enter a chart

This uses the mechanism of `pf-5.19-v1`, under a new chart model identifier, **`pf-5.31-fs-v1`**, in a new library,
`lib_deeplib531.js`:
* **The correction:** for each pot that passed its own values test (rule F1 below), per player and hand class:
  correction = ū − estimate, both at the ranges of chart E.
* **Round 1:** the chart is solved again, with value = estimate at the current ranges + correction. Pots that failed
  F1, and all other pots, keep the 5.18 estimate.
* **Round 2, only if rule F4 says so:** set 1 and set 2 are solved again on those pots at the round-1 ranges, and the
  corrections are replaced.

Never more than two rounds.

**Fewer flops than in 5.19.** In 5.19 each round's correction came from 12 random flops, so the correction was mostly
flop noise. Here it comes from 128 weighted flops whose noise against held-out random flops has been measured (item 11).

**What stays as it is:** all existing chart models (5.18, `pf-5.19-v1`, `cash-5.20-v1`, `cash-5.27-sl-v1`,
`cash-5.28-pt-v1`, `pf-5.29-3w-v1`) and all existing libraries keep their bytes. Old files load as before.

## 5. The rules a new chart must pass before it is shown first

All would be written before any Stage A solve.

| Rule | What must hold | If it fails |
|---|---|---|
| **F1** values, per pot | V11 and A11 of item 11, on that pot, against its own 164-flop reference | that pot keeps the estimate |
| **F2** twin charts | Two charts are solved: one with set 1's values only, one with set 2's. The weighted range difference between them must be smaller than the difference between either one and the 5.18 chart. | no chart is shown first: the change is within the noise of the set |
| **F3** convergence | the new chart's preflop exploitability in its own model is at most 0.0015 bb a hand (the 5.19 tolerance) | not shown first |
| **F4** range movement | Where a pot's ranges in the round-1 chart moved by more than a threshold fixed in the plan from the twin difference, round 2 is run. The round-2 chart must differ from round 1 by less than F2's twin difference. | not shown first |
| **F5** B0 | every existing chart model trains to the same bytes, and every library keeps its bytes | release refused |
| **F6** your PC | The raw results zip from your PC recomputes to the same verdicts here. The launcher's own checks pass on your PC. | not shown first |

Only if F1 to F6 all pass would `pf-5.31-fs-v1` be shown first, and then only for six-max 25 bb. Each other chart needs
its own Stage B run through the same rules. Until then the 5.18 charts stay first.

## 6. Risks, stated plainly

* **The shared bias.** On solved values the two sets share about 4 of their 5 to 6 points² of error (a rough split
  that rests on unproven assumptions). The twin rules A11 and F2 cannot see that part. V11 and F1, against random flops,
  are the real checks. Stage 0 targets the known cause.
* **The worst pot.** On UTG against the SB the sets are worse than a typical random set on exact equity, so that pot may
  fail F1. If it does, it keeps the estimate.
* **One pot of evidence.** Everything rests on one pot. Seven new V11 tests, each at a 95% bound, mean a pot that gains
  nothing could still pass by chance. The plan should report how many would be expected to pass by chance, so that the
  count of passes can be read against it.
* **Range dependence.** The values are solved at the ranges of chart E. Rule F4 covers how far the new chart's ranges
  move from them.
* **The abstraction.** The flop solves use one bet size a street, all-in raises, and stop at 0.5% of the pot. The values
  are those of that abstraction.
* **Cost.** Stage A is the longest PC run so far, about 10 to 19 hours, estimated but not measured on your PC. It is
  resumable.
* **If Stage A gives fewer than three passing pots, stop.** The chart model would change too little of the chart to be
  worth a new identifier. That outcome would be reported plainly, and the line of work stopped.
