# EightMax 5.25: measurements

Everything here was measured on the development machine (an Ubuntu container, 4 logical processors, 16 GB), not on
your PC. The rules were written in `release-5.25/plan-5.25.json` and committed before the runs they govern (plan
`0f2da22`; amendment 1 `8b1f558` and amendment 2 `2746434` before any run of item 3; amendment 3 `64c6fcd` is housekeeping;
amendment 4 `dc4114a` before the control seeds of X2 finished and before the 20-seed check was written).
**No percentage of GTO follows from any number here.** With more than two seats NashConv is not exploitability.

The machine was loaded during items 1, 2 and 4 (up to 7 processes on 4 logical processors). Nothing in those items
depends on time: training at a fixed deal count is deterministic, and item 4 measures memory. Item 3 is an
equal-time comparison and ran alone (section 3).

## 1. Item 1: C1(d) by the agreement rules

The 5.20 check compared two rounding-noise figures of the native and JavaScript cores at 100 iterations and asserted
that the raked one was at most twice the plain one. 5.21 showed the figures are noise (exact ties broken by rounding).
5.25 replaces it in `tests/v520_hu.test.js` by the agreement rules of 5.21, at 100 and 1,000 iterations, one turn spot,
with and without rake:

* **A1** (no rake: zero-sum): the intervals [-BR1, BR0] of the two cores intersect. **A1r** (rake: not zero-sum):
  for each core and seat, best-response value >= policy value (to 6e-9).
* **A2**: each core's own figure is within 1e-3 points of the double-precision evaluation of its strategy
  (`/api/check64` for the native core, `check64()` for the JavaScript core).
* **A3**: both below 0.5 points at 1,000 iterations.

A second test feeds the rules a disagreement and requires a rejection.

| | runs | passed | failed |
|---|---|---|---|
| new check (5.25), each run a fresh process and host | 20 | **20** | 0 |
| old check (5.20/5.24), same machine, information | 20 | 13 | **7** |

The old check failing 7 times in 20 on an unchanged engine is what made it unusable. Files: `validation/5.25/c1d/`.

## 2. Item 2: the rbes blow-ups on rg-river3

### 2.1 Reproduction (rule R0): passed

Training at a fixed deal count is deterministic. At exactly the deal counts your PC reached in 1,024 s (5.23,
`release-5.23/your-pc/rbes-1024-results/raw.jsonl`) the development machine gives your PC's NashConv **bit for bit**:
rbes-5.10-v1 on 5145, 5139, 5142, 5146, 5148 and 5138 (6 of 6) and the default trainer on 5145, 5139 and 5142 at its
own counts (3 of 3). The blow-ups are a property of the training on those seeds, not of your PC or of timing.

### 2.2 When it happens

NashConv and per-seat gains at 14 to 17 checkpoints (`validation/5.25/rbes-blowups/trace/`, tool
`tools/rbtrace525.cpp`). Final values at your rbes counts:

| seed | rbes-5.10-v1 | largest after 96M (at) | default, same deals | default, its own 1,024 s count |
|---|---:|---:|---:|---:|
| 5145 | 1.73e-3 | 5.35e-3 (128M) | 5.03e-4 | 2.39e-4 |
| 5139 | 5.81e-4 | 5.81e-4 (final) | 3.71e-4 | 1.31e-4 |
| 5142 | 6.78e-4 | 6.78e-4 (final) | 6.22e-4 | 1.76e-4 |
| 5146 (control) | 4.27e-5 | 4.49e-4 (128M) | | |
| 5148 (control) | 6.66e-5 | 1.91e-4 (120M) | | |
| 5138 (control) | 6.02e-5 | 1.57e-4 (104M) | | |

* **The jumps are transient and come almost entirely from one seat's gain**, usually seat 0 (5145: seat 0 gain
  1.7e-5 at 96M, 2.0e-3 at 112M, 5.3e-3 at 128M, 1.7e-3 at the end; the other two seats stay below 1e-4).
* **They happen on the control seeds too.** 5146 reaches 4.49e-4 at 128M (seat 0) and is back to 4.3e-5 at its final
  count; 5148 reaches 5.2e-4 at 64M (seat 0). Whether a seed looked like a blow-up on your PC depended on whether the
  1,024 s stop fell inside an excursion.
* **Counted (description, not a rule):** after 32M deals, 8 of 54 rbes-5.10-v1 checkpoints are more than 3 times the
  lowest earlier value of the same run, on 4 of 6 seeds (largest 40 times, 5145 at 128M). The default trainer: 0 of
  24 (3 seeds). It has smaller bumps of the same kind (5145: 5.0e-4 at 112M, 1.03e-3 at 128M, seat 0).

### 2.3 What the strategies show

The game has 25 decision nodes and 27 hands per seat, so whole states can be compared (`tools/rbtrace525.cpp`'s
helpers in `validation/5.25/rbes-blowups`: `probe2.cpp` exports states at checkpoints, `walk.py` compares every
node's average strategy).

* Seat 0's average strategy at the root never goes all-in (frequency 0.0000 at 96M and at 104M on 5145).
* The largest changes of the average strategy between 96M and 104M (5145, rbes-5.10-v1) are all at the nodes after
  that all-in: seat 1 facing it (`path [1]`) and seat 2 after seat 1 calls (`path [1, 0]`), by up to 0.10 in eight
  million deals; there the current strategy is the opposite of the average (fold 1.00 where the average calls 0.97).
  The same nodes move between 104M and 112M, and with R2 off (X1) between 16M and 24M (by up to 0.26).
* Reading: those responses only deter an action seat 0 does not take. Their regrets grow only while seat 0's current
  strategy uses the all-in, but their average is updated on every deal, and with linear weighting the most recent
  deals carry most of the average's weight (from 96M to 104M, 15% of it). When the responses drift, seat 0's best
  response is the all-in, and its gain jumps until the responses are relearned. This is a description of the
  observed states; by the plan's rule it is not a demonstrated cause (2.4).
* **Not the cause, measured:** large importance weights (an instrumented build logged every update whose weight
  1/sp exceeded 300, `rbes-5145-weights-to-104M.txt.gz`, 6.7 MB, delivered beside the archive in
  `release-5.25/rbes-blowups/` to keep the archive below the repository's 100 MiB file limit: bounded, at most 900 for seat 0 and 632 for seats 1 and 2,
  the same before and through the jump); and the exact terminal children of rule R2 (X1, R2 off: 5145 jumps earlier,
  3.58e-3 at 24M).

### 2.4 The cause rule: not met

X2 changes one setting: `"weighting":"linear"` -> `"uniform"` (plan amendment 4, written before the control seeds
finished).

| seed | rbes-5.10-v1 | X2 | X2 / rbes-5.10-v1 | X2 / default (same deals) | rule |
|---|---:|---:|---:|---:|---|
| 5145 | 1.73e-3 | 1.05e-4 | 0.06 | 0.21 | blow-up removed: yes |
| 5139 | 5.81e-4 | 1.10e-4 | 0.19 | 0.30 | yes |
| 5142 | 6.78e-4 | 1.15e-4 | 0.17 | 0.18 | yes |
| 5146 | 4.27e-5 | 7.70e-5 | **1.80** | | within 1.5: **no** |
| 5148 | 6.66e-5 | 1.01e-4 | **1.52** | | **no** |
| 5138 | 6.02e-5 | 1.21e-4 | **2.02** | | **no** |

X2 has no excursion (0 of 60 checkpoints after 32M above 3 times the lowest earlier value; no checkpoint after 96M on
the three seeds above 1.11 times its value at 96M), and it is below the default trainer on all six seeds (0.18 to
0.60 times, the default at its own 1,024 s count for the controls). But it is 1.5 to 2.0 times rbes-5.10-v1 on the
three control seeds, so **by the rule no cause is stated**. 5.25 states when it happens (2.2) and what the states show
(2.3).

### 2.5 Fix: not offered in 5.25; your PC decides

The candidate rbes-5.25-uniform (rbes-5.10-v1 with uniform weighting) meets part 1 of the fix rule on the development
machine (the three seeds within 1.5 times the default at the same deal count: 0.21, 0.30, 0.18). Part 2, the 20
seeds, is `Run 5.25 rbes uniform check.bat` on your PC: 20 runs, each to the deal count rbes-5.10-v1 reached there in
5.23 (whose NashConv is already recorded), at most six at a time, about 1.5 hours; it first reproduces the development
bits on three seeds. The candidate is offered as an explicit setting in a later release only if the 95% interval of
the paired ratio is not above 1. Until then nothing changes: rbes-5.10-v1 is unchanged, Automatic is unchanged, and
studies keep their trainer.

## 3. Item 3: rbes with Compact and Detailed hand groups

### 3.1 What could be compared (amendment 1)

rbes-5.10-v1 refuses representative turn and river groups, so 16 of the 20 game-grouping pairs of the plan cannot
train with rbes at all (the page refuses them too). For turn and river starts with groups Automatic cannot choose rbes
in any case; nothing here changes that. The four accepted pairs: rg-hu-flop and rg-flop3c, each with Compact and
Detailed groups. Seeds 5251 to 5260 paired; equal training time 16 s and 64 s, one thread, table limit 512 MiB, the
arms alternating order with the seed, exact NashConv in the Exact-cards game; `eqtime --unit525` (amendment 2), on 3
otherwise idle logical processors; Bonferroni over 8 intervals (level 0.05/8 each).

### 3.2 Result

Ratio = geometric mean over 10 seeds of NashConv(rbes) / NashConv(default) at equal time (below 1 favours rbes):

| game | grouping | 16 s | 64 s | equal deals 16 s / 64 s (information) |
|---|---|---|---|---|
| rg-hu-flop | Detailed | **0.673** [0.661, 0.685] better | **0.795** [0.762, 0.830] better | 0.328 / 0.456 |
| rg-flop3c | Detailed | **0.922** [0.884, 0.961] better | 0.982 [0.948, 1.017] unresolved | 0.611 / 0.810 |
| rg-hu-flop | Compact | 0.997 [0.983, 1.010] unresolved | 1.002 [0.996, 1.009] unresolved | 1.027 / 1.023 |
| rg-flop3c | Compact | 1.017 [0.989, 1.046] unresolved | 1.005 [0.987, 1.023] unresolved | 1.026 / 1.014 |

240 rows, no errors, no run at the table limit. rbes trains 0.22 to 0.34 times the default's deals in the same time.
With Compact both trainers sit at the grouping's own error (NashConv about 1.4 to 1.8 in the Exact-cards game, the same
at 16 s and 64 s), so the trainer cannot matter there. With Detailed rbes is ahead, and its advantage shrinks from
16 s to 64 s on both games.

### 3.3 Rule G

* **Detailed: not a candidate.** Better on 3 of the 4 cells, unresolved on rg-flop3c at 64 s; rule G needs better on
  both games at both budgets.
* **Compact: not a candidate.** Unresolved everywhere.
* **Worse nowhere, no table limit:** neither grouping is closed; a later measurement may reopen the question.

Automatic keeps the default trainer for grouped studies, as in 5.24. Explicit rbes with Detailed groups stays allowed
with its note. `Run 5.25 grouped rbes comparison.bat` (256 s, your PC) still ships; by amendment 2 its result is
information only for both groupings now. Files: `validation/5.25/grouped/`.

## 4. Item 4: Detailed grouping memory, measured by the engine

5.22 reported Detailed peaks of 6.5 GiB (default trainer) and 10.0 GiB (rbes) on flop3-kings. 5.23 found those were
the peaks of the measuring tool (`mwcli --monitor` keeps several copies of the state). 5.25 measures the same runs with
`mwcli --memory523` (the engine's own process peak: create, train, export once; `ru_maxrss`), 4 threads.

| run | updates | rows | table MiB | peak after training MiB | peak with the export MiB | 5.22 figure |
|---|---:|---:|---:|---:|---:|---|
| flop3-kings Detailed, default, budget 2,048 | 1,276,773 | 8,401,991 | 949 | 1,221 | **2,210** | 6.5 GiB |
| flop3-kings Detailed, rbes, budget 2,048 | 12,800 | 14,009,697 | 1,292 | 1,335 | **3,426** | 10.0 GiB |
| flop3-kings Detailed, rbes, 30 s (stops at the budget) | 16,832 | 16,772,629 | 1,461 | 1,506 | 4,014 | |
| flop3-queens-6max Detailed, default, 30 s | 760,150 | 8,160,648 | 737 | 756 | 1,950 | |
| flop3-queens-6max Detailed, rbes (stops at the budget) | 8,782 | 16,772,929 | 1,457 | 1,500 | 3,981 | |
| flop3-kings / flop3-queens-6max Ranked, both trainers | | | 126 to 274 | | 213 to 460 | |

The rows and the table of the first two runs equal 5.22's exactly: the same training, measured correctly. The export
roughly doubles the peak after training (the 30 to 50% margin of 5.23 was for smaller states).

**The 5.21 preflop projection.** 5.21's warning that only Compact fits on the eight preflop fixtures did not come from
`--monitor`: it scaled the engine's own table size linearly to the fixture's budget. Measured at full length with a
budget of 8,192 MiB:

| fixture | updates | table MiB (5.21 projection) | table MiB measured | peak MiB measured |
|---|---:|---:|---:|---:|
| btn25-open, Detailed, default | 4,000,000 | 8,353 | 6,613 | **10,462** (export 3,799) |
| icm6-bb-call, Detailed, default | 8,000,000 | 10,783 | 7,173 | **7,301** (1,014 rows; export 0.04) |

**What changes.** No limit in the code relied on the 5.22 figures (the 1,536 MiB cap derived from them was removed in
5.24, by measurement B of 5.23). The two 5.22 notes that cite 6.5 and 10.0 GiB (`VALIDATION-5.22.md`,
`FINAL-REPORT-5.22.md`) now carry the correction. The 5.21 statement that on the preflop games "Compact stays the only
choice that fits" (`RELEASE-5.21.md`) was not a limit in the code, and it does not hold for the two fixtures measured
directly: their Detailed peaks, export included, are 10.2 GiB and 7.1 GiB, below 16 GB with more than 2 GB to spare.
That note now carries the correction. The other six preflop fixtures were not measured; they have the same number of
strategy rows as icm6-bb-call. Nothing else changes: the fixtures keep Compact and their recorded results, because
fixtures keep their bytes. Files: `validation/5.25/memory/`.
