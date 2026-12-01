# EightMax 5.21: measurements

Build `a03b4ec393af1d3a`. Everything here was measured on the development machine (an Ubuntu container, 4 logical
processors), not on your PC; the Windows programs ran under Wine 9.0 on the same processor (AVX2 and FMA, so the
Windows host chose its AVX2 build, as it will on your i7-13700F). The rules were written in
`validation/5.21/plan.json` and committed (`460fb35`, 2026-12-01 16:23 UTC) before any of these runs; one amendment
(`043d3d1`, 16:44 UTC) corrected a unit and is described in section 1.3. **No percentage of GTO follows from any
number here.** For more than two seats NashConv is not exploitability.

## 1. Fix 2: why the bounty training rule of 5.15 failed on bubble4

### 1.1 The rule (plan.json, "fix2")

* **L1:** bubble4 (`tools/eqtime-specs`), variants plain, pko, ko, fgs1, pko+fgs1 exactly as 5.15 built them (the
  function is taken from `validation/5.15/convergence515.py`), seeds 5141-5145, default trainer, one thread,
  2,000,000 / 8,000,000 / 40,000,000 deals (40,000,000 = 10,000,000 updates, the default trainer's ceiling), exact
  NashConv of the average strategy over the unit (prizes plus all bounties).
* **L2:** pko and ko, seeds 5141-5143, the counter-based philox64 streams (no ceiling), one training continued to
  40, 100, 200 and 400 million deals.
* **A defect is indicated** if a variant's geometric mean does not fall by at least 2 from 8M to 40M (L1) or from 40M
  to 400M (L2), or if the seeds' values at the largest budget differ by more than 1e-4 of the unit. Otherwise **slow
  convergence**, with the fitted rate b (NashConv proportional to deals^-b) and the deals needed, by extrapolation.

### 1.2 Result: slow convergence by the rule; no part of the defect rule triggered

```
8,000,000 deals reproduce the exact NashConv of 5.15 bit for bit: 25 of 25 units

L1 (default trainer): relative NashConv, geometric mean over 5 seeds
variant        2000000      8000000     40000000   rate b  8M->40M  seeds' values differ by
plain        2.235e-09    1.398e-10    5.589e-12    2.000   x25.0   4.7e-11 of the unit
pko          1.936e-05    2.382e-06    2.531e-07    1.446   x 9.4   3.1e-05
ko           4.956e-06    3.536e-07    1.414e-08    1.957   x25.0   3.0e-06
fgs1         9.649e-08    6.032e-09    2.413e-10    2.000   x25.0   2.1e-08
pko+fgs1     1.223e-08    7.646e-10    3.059e-11    2.000   x25.0   8.9e-11
```

```
L2 (philox64 streams, seeds 5141-5143): relative NashConv, geometric mean over seeds
variant       40000000    100000000    200000000    400000000   rate b  40M->400M
pko          2.620e-06    4.857e-07    1.236e-07    3.102e-08    1.928   x84
ko           7.209e-08    1.153e-08    2.883e-09    7.208e-10    2.000   x100
per seed (40M, 100M, 200M, 400M):
  pko  5141: 4.24e-07 6.78e-08 1.69e-08 4.24e-09   5142: 2.33e-05 5.53e-06 1.45e-06 3.66e-07   5143: 1.82e-06 3.06e-07 7.69e-08 1.93e-08
  ko   5141: 4.05e-07 6.48e-08 1.62e-08 4.05e-09   5142: 1.75e-07 2.81e-08 7.02e-09 1.75e-09   5143: 5.27e-09 8.44e-10 2.11e-10 5.27e-11
```

**What the numbers say.**

* **ko, fgs1 and pko+fgs1 converge at the same rate as plain** (b = 2.000, NashConv falls 25 times for 5 times the
  deals). They are not slower; they start further away, so their ratio to plain is the same at every budget (ko
  about 2,530, fgs1 about 43, pko+fgs1 about 5.5, at 8M and at 40M deals alike). **The ratio half of the 5.15 rule
  (at most 3 times plain) can never be met by them at any budget**: the rule compared constants, not rates. That
  is a fault of the rule, not of the trainer.
* **pko is the one slower variant in L1** (b = 1.45), and that comes from one seed. Seeds 5141 and 5142 fall at the
  plain rate; seeds 5144 and 5145 fall 22 times from 8M to 40M; **seed 5143 rose**: 3.55e-6 at 8M, 2.2e-7 at 32M,
  1.52e-5 at 40M (section 1.4).
* **With the philox64 streams (L2) pko and ko fall at every step in every seed**, at the plain game's rate (b = 1.93
  and 2.00); pko's seeds differ by a factor of about 90 in where they are, not in how fast they fall.
* Deals needed, **extrapolated** from the fitted rate (not measured): to reach a relative NashConv of 1e-8 (one
  hundred-millionth of the prize pool and bounties), about 4.8e7 deals for ko, 6.2e6 for fgs1, 2.2e6 for pko+fgs1,
  9.5e5 for plain; pko 3.7e8 (L1, its rate pulled down by seed 5143) or 7.3e8 (L2); ko 1.1e8 by L2. To reach the
  level the 5.15 rule asked for (4.2e-10): about 2.4e8 deals for ko, 3.0e7 for fgs1, 1.1e7 for pko+fgs1, 3.3e9 for
  pko (L1). At the speed 5.15 recorded on this machine (8,000,000 deals of bubble4 in about 11 to 14 seconds on one
  thread, roughly 600,000 deals a second), 1e-8 takes seconds for every variant but ko (about 80 seconds) and pko
  (about 10 minutes); 4.2e-10 takes about 7 minutes for ko and about 1.5 hours for pko.
* **The mechanism statement the plan allowed** ("mixed equilibrium under bounties, pure without") **is not made**:
  its condition failed (plain bubble4 also has 4 to 8 of 28 information sets with a largest probability below 0.99
  at 40M deals).

### 1.3 Amendment 1 (a unit, before the last rungs were run)

`mwcli`'s second argument counts updates, not deals; these specs train 4 deals an update. 5.15's script passed its
"deals" to it unchanged, so **the 5.15 table headed "deals" (20,000 / 200,000 / 2,000,000) is in updates**: its raw
records hold 80,000 / 800,000 / 8,000,000 training deals. My ladder copied that. Amendment 1 (committed before the
2,000,000-deal and 40,000,000-deal rungs and before L2) passes deals / 4 to `mwcli`. The units already run under the
wrong unit (8M and 32M deals) were kept: the 8M rung is the plan's, the 32M one is shown as an extra point and enters
no rule. I had seen their progress lines.

### 1.4 After the measurement (it changes no verdict): seed 5143 of pko, 5.10 streams

Continued from the 32M state in steps (a continued training is byte-identical to an uninterrupted one, tested since
4.6; the 40M state reached this way is the L1 state's NashConv): relative NashConv 2.22e-7 (32M), falling evenly to
1.51e-7 (38.8M), then seat 1's gain rises from 1.2e-7 at update 9,706,250 to 5.8e-6 at 9,709,375, 1.3e-4 at
9,710,937, 3.9e-4 at 9,712,500 and 2.4e-3 at 9,725,000 chips, and stays (`validation/5.21/fix2/diag5143`). The same
seed and variant with the philox64 streams falls evenly over the same deals: 2.76e-6 at 32M to 1.82e-6 at 40M, no
jump. **I did not establish the cause.** It is either a long excursion of sampled CFR on this variant or an effect of
the 5.10 streams, whose per-deal action streams repeat earlier ones under frozen batches (proved in 5.11:
43,880,754 of 640,000,000 at the 10,000,000-update limit for one seed; these specs train in frozen batches of 4
with per-deal action streams). 5.11 found "no measurable harm" from the repeats; this is the first sign of one, in
one seed, and it is not a proof.

**Recommendation:** for long trainings of bounty studies use the philox64 streams (`"trainingStreams":"philox64"` in
an `mwcli` spec or study; the Multiway tab of the page trains with the 5.10 streams, as since 5.11), and judge a
bounty study by its NashConv at two budgets rather than by a fixed ratio to the plain game.

## 2. Fix 3: what Detailed costs against Compact

Native trainer (`mwcli`, one thread), 200,000 deals, seeds 5211-5213, each seed's Compact and Detailed run back to
back; medians over seeds (`validation/5.21/fix3`). **The machine was loaded** (load average about 5 on 4 logical
processors: the fix-2 ladder ran beside it); the speed ratios are paired back to back, the absolute speeds are not
your PC's.

```
fix 3: Detailed against Compact, native trainer (mwcli, one thread), 200000 deals, seeds [5211, 5212, 5213]; medians over seeds
fixture              street     n    Compact   Detailed   memory      rows    speed      budget      projected fits 16GB Fast preset (Detailed, 1,000 updates)
btn25-open-6max      preflop    3     90.6MB    418.4MB    4.60x     1.80x    0.39x     4000000        8369 MiB     False 2.27 MiB of 48
btn25-open           preflop    3     91.5MB    417.7MB    4.58x     1.81x    0.37x     4000000        8353 MiB     False 2.27 MiB of 48
fgs4-bubble-bb-call  preflop    3     11.5MB    269.6MB   23.54x     1.00x    0.59x     8000000       10785 MiB     False 0.08 MiB of 48
flop3-kings          flop       3     10.9MB    269.5MB   24.56x    17.21x    0.33x     4000000        5390 MiB      True 4.75 MiB of 48
flop3-queens-6max    flop       3     10.9MB    299.3MB   27.34x    21.13x    0.33x     4000000        5986 MiB      True 4.95 MiB of 48
flop6-jack           flop       6     19.2MB    180.1MB    9.37x     7.97x    0.49x     4000000        3601 MiB      True 3.98 MiB of 48
icm6-bb-call         preflop    3     11.4MB    269.6MB   23.57x     1.00x    0.14x     8000000       10783 MiB     False 0.08 MiB of 48
icm8-bb-call         preflop    3     11.5MB    269.5MB   23.52x     1.00x    0.17x     8000000       10781 MiB     False 0.08 MiB of 48
pko6-bb-call         preflop    3     11.5MB    269.6MB   23.54x     1.00x    0.16x     8000000       10785 MiB     False 0.08 MiB of 48
sat5-bubble-bb-call  preflop    3     11.5MB    269.6MB   23.54x     1.00x    0.15x     8000000       10785 MiB     False 0.08 MiB of 48
satfield-bb-call     preflop    3     11.5MB    269.6MB   23.54x     1.00x    0.14x     8000000       10785 MiB     False 0.08 MiB of 48

median memory ratio 23.54, median speed ratio 0.33; Detailed fits the Fast preset on every game: True
deals per second, Compact: 38670 to 397272
```

* **Memory:** Detailed needs 4.6 times Compact's table on the two preflop open-raise games, about 23.5 times on the
  six preflop shove games (the same number of strategy rows; the hand-group dictionary, one key per sampled board,
  is what grows), and 9 to 27 times on the three flop games (8 to 21 times the rows).
* **Speed:** 0.14 to 0.59 times Compact's deals per second (median 0.33).
* **Fits in 16 GB (the plan's rule: the table scaled linearly to the fixture's largest recorded budget, at most
  8,192 MiB):** yes on the three flop games (3.6 to 6.0 GiB at 4,000,000 deals); **no on the eight preflop games**
  (8.2 to 10.5 GiB). The projection is linear and the dictionary grows almost linearly at these budgets (111,333 keys
  at 12,500 deals, 430,634 at 50,000 on icm6-bb-call), so I take it as a fair estimate, not a bound.
* **The Fast preset** (1 deal an update, 1,000 updates, 48 MiB, the page's own engine): Detailed's table after the
  preset's 1,000 updates is 0.08 to 4.95 MiB on every one of the 11 games, so by the rule the preset now uses
  Detailed with its 48 MiB unchanged.
* Equal time was not measured again: 5.16 compared the groupings at equal time (its rule R2).

Correction: plan.json says "13 shipped fixtures that use Compact"; there are 11 (the list is in the table). The rule
applies to every one of them; nothing else changes.

## 3. Fix 4: the heads-up solver's cores without rake

`tools/hu521.js`, `validation/5.21/fix4/hu521.json`. Four presets (tree "fast", the ranges of
`tools/hu520_bits.js`, pot 6, stack 40), no rake, checkpoints 1, 5, 10, 30, 100, 300, 1,000 iterations. Every core's
stored average strategy is scored by a double-precision evaluator: the JavaScript core's own (it computes in double)
for the JavaScript and WebAssembly cores, the new `/api/check64` for the native solver.

### 3.1 The rules (plan.json), and how they came out

| Rule | Ks7d2c | Qh8s4d | Jc9c3h | Td6s5s |
|---|---|---|---|---|
| A1: every pair's intervals [-BR1, BR0] intersect (they contain the game value) | holds | holds | holds | holds |
| A2: each core's own figure within 1e-3 points of the double evaluation (largest seen: 1.8e-5) | holds | holds | holds | holds |
| A3: every core below 0.5 points at 1,000 iterations (0.0037 to 0.0117) | holds | holds | holds | holds |
| **Agreement (A1, A2 and A3)** | **agree** | **agree** | **agree** | **agree** |
| Cause rule: precision amplification (i), (ii), (iii), and native threads (ii) | **yes** | **no**: native (ii) fails | **no**: native (ii) fails | **yes** |

Nine cores: JavaScript, wasm-simd, wasm-scalar, two test variants of the JavaScript core (regrets and strategy sums
in double; and the same with player 0's weights one float32 unit up), the Linux native solver with 1 and 4 threads,
and the Windows `EightMax.exe` under Wine (AVX2 build) with 1 and 4 threads.

```
Largest |difference| of exploitability over the checkpoints (points of the pot; double evaluations):

pair                Ks7d2c    Qh8s4d    Jc9c3h    Td6s5s
js/simd           1.46e-02  1.25e-01  1.59e-01  3.48e-02
simd/scalar       0.00e+00  0.00e+00  0.00e+00  0.00e+00
js/js64           1.42e-02  6.90e-02  2.52e-01  5.21e-02
js64/js64p        3.21e-02  8.65e-03  1.79e-02  4.23e-02
js/native1        2.14e-02  7.39e-01  2.96e-01  1.31e-01
native1/native4   4.56e-02  1.69e-02  8.98e-02  1.23e-01
js/win1           3.48e-02  5.63e-01  3.19e-01  1.70e-01
win1/win4         1.43e-02  1.61e-02  1.09e-01  9.75e-02
native1/win1      3.03e-02  1.75e-01  2.28e-02  3.02e-01

after 1 iteration, every pair within 2.1e-05 points; at 1,000 iterations every core between 0.0037 and 0.0117 points
```

The whole table, every core at every checkpoint: `validation/5.21/fix4/fix4-tables.txt`.

**The cause rule failed as written on Qh8s4d and Jc9c3h**: there the native solver's difference from JavaScript (up
to 0.74 points on Qh8s4d) is more than three times what changing its own thread count produces, so by the rule
"precision does not explain that preset". I searched, below.

### 3.2 After the measurement (it changes no verdict): the cause

`validation/5.21/diagnostics/tie521.sh` (two experimental patches applied to a copy of the source, never shipped).

1. **The trees are the same** (nodes, decisions, chance nodes, terminals, data size, boards: equal on all four
   presets) and the update rule is the same (DCFR alpha 1.5, beta 0, gamma 3, the same discount code).
2. **Without a chance node the cores agree**: on a river spot all cores stay within 1.5e-6 points over 6 iterations;
   on a turn spot where every turn bet is all-in (no decision after the river card) within 1.6e-5. **With decisions
   after a chance node they part at once**: on a small turn spot, JavaScript against wasm-simd 0.10 to 0.16 points and
   native against JavaScript 0.22 to 0.81 points within 6 iterations.
3. **The mechanism is regret matching at exact ties.** Regret matching is discontinuous at zero: a hand whose
   actions' values tie exactly has zero regret everywhere and plays uniformly; if rounding leaves +1e-16 (double)
   or +1e-7 (float32) of the pot on one action, it plays that action purely. Summing over 44 or 45 cards turns exact
   ties into rounding noise, and each core rounds differently. Counting a regret within eps x P0 of zero as zero:
   * the JavaScript core with float32 against double storage: largest difference over 10 iterations 0.126 to 6.8e-7
     (turn spot), 0.069 to 2.3e-5 (Qh8s4d), 0.252 to 2.2e-6 (Jc9c3h), with eps = 1e-9;
   * **native against JavaScript**, both with eps = 1e-5 (the float32 scale): 0.739 to 0.0017 (Qh8s4d), 0.296 to
     0.0014 (Jc9c3h, the difference 5.20 did not trace), 0.193 to 0.0012 (Td6s5s), 0.021 to 0.0007 (Ks7d2c).
   With eps = 1e-9 native did not come closer: float32 noise is larger than that.
4. So **the 5.20 suspicion (single against double precision) is right about the source and wrong about the way it
   acts**: not a slow accumulation over the iterations, but tie-breaking by rounding noise, from the first
   iterations after a chance node. Float32 cores (WebAssembly, native) have larger noise, so they break more ties
   differently; native and WebAssembly differ from each other because their arithmetic order differs.
5. **Nothing here is a defect of a core**: every pair satisfies A1 at every checkpoint (no core's interval excludes
   the game value), and every core converges (A3). They are different, equally valid runs of the same algorithm.
   Snapping ties would make the cores agree to about 1e-3 points, but it changes training, so it would need its own
   identifier; it is not in 5.21.

### 3.3 The new full-precision check of the native solver

`/api/check64` (POST, an empty body) scores the open solution's stored average strategy in double and returns the
root values and best responses of both players, the exploitability by the formula of `/api/status`, the float32
figure beside it and, without rake or ICM, the interval [-BR1, BR0]. Over all presets, checkpoints and thread counts
the native float32 figure was within 1.8e-5 points of the double one (Linux), 1.1e-5 (Windows under Wine).

### 3.4 Which core to trust until the cores agree in trajectory

By the plan's rule (the smallest largest |own figure - double evaluation|): **the JavaScript core** (0 by
construction: its figure is its double evaluation), then WebAssembly (6.8e-6) and native (1.8e-5). In practice:
trust any core's printed exploitability to about 1e-4 points of the pot; trust any core's strategy as much as its
exploitability says; and expect two cores to give different strategies of about the same exploitability.
