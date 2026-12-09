# EightMax 5.33: the chart model pf-5.31-fs-v1 (six-max 25 bb)

The plan is `plan-5.33.json`. It was committed (3ca27c3) before any chart of pf-5.31-fs-v1 was solved. Rules F1 to F6
and the stop rule are copied from `plan-5.32.json` word for word. There is no amendment.

**The result in one line.** F1, F2, F3 and F6 pass, and F5 is checked by B0. **Rule F4 is not decided.** The round-1
chart moved the ranges of all 7 corrected pots by more than the twin charts differ, so F4 calls a second round. That round
would take about 7.8 hours here, over the plan's 6 hours. It is therefore shipped as a PC launcher and has not run.
**Nothing is shown first.** The 5.18 chart stays the default for six-max 25 bb. The new chart can be picked on the page
and is marked experimental.

## Step 1: your Stage A results (rule F6)

The zip `EightMax-5.32-stageA-results.zip` is filed byte for byte in `release-5.32/pc-results/`:
10,024,584 bytes, SHA-256 `17d6ff9f…055a4`.

**Recomputation.** Every F1 number and verdict was recomputed from the raw `num` and `den` of every solve, twice:

* with the shipped tools (`tools/pf532a.js`): bit for bit;
* with an independent Python and numpy recomputation (`validation/5.33/stageA-check/f6check.py`, written apart from the
  JavaScript): the largest relative difference from your report is 2.0e-14, and every verdict is the same.

The report, the values and the summary from your PC are kept byte for byte (`recompute-sha256.txt`).

**F6(b) checks, all PASS.**

* The kit files match their manifest.
* The class weights add up to 1.
* Each of the 7 pots holds exactly its 292 results, nothing missing and nothing extra.
* Every result belongs to its job (pot key, flop cards).
* `num` and `den` hold 169 finite values for both players.
* The count is right and the stop rule says GO ON.

| pot | share of deals | MSE ×1e4: estimate / set 1 / set 2 | V11 D1 [95%] | V11 D2 [95%] | F1 |
|---|---|---|---|---|---|
| SB Limp, BB Check | 9.9% | 63.39 / 14.07 / 15.47 | 49.31 [25.00, 71.22] | 47.92 [21.05, 70.66] | PASS |
| CO Raise 2, BB Call 1 | 4.9% | 27.02 / 10.87 / 10.93 | 16.15 [1.75, 30.71] | 16.09 [0.91, 31.41] | PASS |
| HJ Raise 2, BB Call 1 | 4.6% | 27.35 / 10.14 / 10.49 | 17.20 [2.97, 31.29] | 16.86 [1.16, 32.03] | PASS |
| UTG Raise 2, BB Call 1 | 3.9% | 27.14 / 11.12 / 10.79 | 16.02 [1.29, 30.81] | 16.35 [**−0.50**, 32.43] | **FAIL** |
| SB Limp, BB Raise 3, SB Call 2 | 1.8% | 90.12 / 8.00 / 8.78 | 82.12 [57.26, 105.66] | 81.34 [51.45, 107.86] | PASS |
| SB Raise 3, BB Call 2 | 1.0% | 79.17 / 13.67 / 12.50 | 65.50 [45.55, 84.40] | 66.67 [45.24, 87.79] | PASS |
| UTG Raise 2, SB Call 1.5 | 0.7% | 150.35 / 11.28 / 11.37 | 139.07 [86.96, 190.78] | 138.97 [85.99, 192.97] | PASS |

The shares are of chart E. UTG Raise 2, BB Call 1 fails F1 because the lower bound of D2 is −0.50e-4, below 0. It keeps
the 5.18 estimate. 6 of 7 pass, and by chance alone at most 0.175 of 7 would.

## Step 2: what the rules left open, fixed before measuring

* **Corrected pots.** The six Stage A pots that passed F1, plus the benchmark pot, BTN Raise 2, BB Call 1. The benchmark
  is corrected from its flopset-5.32-v1 solves of 5.32 item 11 (PASS: the tests of F1 on that pot), provided its
  reference record equals the generality record. It does, and it is not counted in the stop rule.
* **Values.** For each pot, u = (u1 + u2) / 2 of the two sets. The correction is round(u − est, 4 decimals), where est is
  the 5.18 estimate at the ranges of chart E.
* **Mechanism.** The values enter through the `solved` table of the pf-5.19-v1 mechanism of `web/lib_deep.js`, which is
  unchanged.
* **Twins.** C1 uses set 1 only and C2 uses set 2 only.
* **Round 2.** It runs here only if its estimate is under 6 hours. Otherwise it goes to the PC and nothing is shown first.
* **Validation launcher.** It must not run while a long PC launcher runs.

## Step 3: the charts

Every chart was solved with the chart procedure of 5.26, unchanged: from zero regrets, stopping when exploitability is
below 0.0005 bb or at 6,000 iterations. The regression suite solves all three again byte for byte (`tests/v533.test.js`).

| chart | values | iterations | exploitability (bb a hand) | packed |
|---|---|---|---|---|
| C1 | set 1 of each corrected pot | 1,000 | 0.00050 | 0.00074 |
| C2 | set 2 of each corrected pot | 1,000 | 0.00049 | 0.00059 |
| R1 | the mean of the two sets | 1,000 | 0.00050 | 0.00073 |

**F2: PASS.** d(C1, C2) = 3.20 points, which is less than min(d(C1, 5.18), d(C2, 5.18)) = min(26.84, 30.04).
d(R1, 5.18) = 28.89.

**F3: PASS.** R1 packed exploitability is 0.00073 bb a hand, within the limit of 0.0015.

**F4: NOT DECIDED.** Round 2 is called on all 7 pots. In the table, m is how far R1 moved the pot's ranges from chart E.
t is how far C1 and C2 differ there (the π-weighted mean |Δreach|, averaged over the two players, in points).

| pot | m | t | m / t |
|---|---|---|---|
| SB Limp, BB Check | 50.3 | 6.2 | 8.1 |
| CO Raise 2, BB Call 1 | 17.9 | 8.5 | 2.1 |
| HJ Raise 2, BB Call 1 | 16.5 | 7.8 | 2.1 |
| SB Limp, BB Raise 3, SB Call 2 | 44.1 | 7.7 | 5.7 |
| SB Raise 3, BB Call 2 | 37.6 | 9.6 | 3.9 |
| UTG Raise 2, SB Call 1.5 | 11.2 | 3.1 | 3.6 |
| BTN Raise 2, BB Call 1 | 21.5 | 9.8 | 2.2 |

**Round 2: on your PC, not run.** The plan's estimate for this machine is 128 solves × each pot's mean development-machine
seconds, summed and divided by 3. That comes to **7.84 hours, over 6 hours**, so round 2 was not run here. It ships as
`Run 5.33 round 2 on this PC.bat` (`tools/kit533r`, runner `tools/pc533r.js`):

* 896 solves (7 pots × 64 + 64 flopset-5.32-v1 flops) at the ranges of R1;
* resumable;
* refused while Stage A or the three-way test of 5.32 runs.

Its estimate for your PC comes from your Stage A seconds for the same pots: **about 4.4 hours at 6 solves at a time
(about 3 to 8)**. The benchmark pot takes its development-machine seconds × 1.099, your PC's measured ratio to this
machine. The ranges of R1 differ from those of chart E, so this is an estimate. The runner measures its first 6 solves and
corrects the estimate as it goes.

The quick trial ran here twice: under Linux Node.js and under Wine with the official Windows Node.js 22.23.5. It solves
the first 6 flops of pot 1, and the report correctly says NOT COMPLETE. The two runs agree number for number
(`validation/5.33/round2-quick/wine-vs-linux.txt`). The regression suite solves one of those flops again and gets the same
numbers.

## Step 4: shown first, or not

**Not shown first.** The reason, from `validation/5.33/chart/decision.json`: "rule F4 is not decided: the round-1 chart
moved the ranges of all 7 corrected pots by more than the twin charts differ (2.1 to 8.1 times as much), so a second
round of flop solves is needed (about 7.8 hours on the development machine, over the 6 hours of the plan: it runs on the
PC and has not run yet)."

The library `web/lib_deeplib531.js` (EM.DEEP_LIB531, model pf-5.31-fs-v1, engine model pf-5.19-v1, six-max 25 bb only)
holds chart R1 with `first: false`. The page:

* six-max 25 bb now has a "Chart" row with "5.18" (the default) and "5.33 flop solves (experimental)";
* the choice is remembered (`dp.src6`);
* eight-max and the other depths are unchanged.

For this chart, the page states:

| pot | values | share of deals (R1) |
|---|---|---|
| BTN Raise 2, BB Call 1 | flop solves (item 11 of 5.32 PASS) | 7.3% |
| CO Raise 2, BB Call 1 | flop solves (F1 PASS) | 6.8% |
| SB Limp, BB Check | flop solves (F1 PASS) | 6.6% |
| SB Raise 3, BB Call 2 | flop solves (F1 PASS) | 6.5% |
| HJ Raise 2, BB Call 1 | flop solves (F1 PASS) | 6.1% |
| SB Limp, BB Raise 3, SB Call 2 | flop solves (F1 PASS) | 3.1% |
| UTG Raise 2, SB Call 1.5 | flop solves (F1 PASS) | 1.0% |
| UTG Raise 2, BB Call 1 | **the 5.18 estimate** (it failed F1) | 3.6% |

Together, the pots with flop-solve values hold 37.4% of deals. 46.7% of deals see a flop without an all-in; the 5.6% in
other flop pots keep the estimate. A browser test (`tools/pf_ui533.js`, Playwright) checks this on the built page: 10 of
10 checks pass.

## Step 5: what changed, in plain numbers (R1 against 5.18; reported, not deciding)

This section reports numbers and decides nothing. The "twin" column is |C1 − C2| on the same number. "Larger" means the
move is larger than the twin difference; "inside" means it is not. These are frequencies over the hands that reach the
spot, in percent. From `validation/5.33/chart/changes.json`.

**First in (fold / raise; for the SB, limp and all-in too).**

| position | 5.18 | R1 | twin | |
|---|---|---|---|---|
| UTG raise | 20.0 | 20.3 | 0.3 | larger |
| HJ raise | 24.1 | 24.3 | 0.1 | larger |
| CO raise | 29.6 | 31.2 | 0.6 | larger |
| BTN raise | 39.7 | 41.4 | 0.3 | larger |
| SB fold | 17.7 | 14.5 | 1.8 | larger |
| SB limp | 60.2 | 46.9 | 2.8 | larger |
| SB raise | 9.6 | 38.5 | 3.2 | larger |
| SB all-in | 12.4 | 0.1 | 1.4 | larger |

For UTG to BTN, limp and all-in first in are below 0.05% in 5.18, R1, C1 and C2, so they are not listed.

**BB against each open (fold / call / 3-bet / all-in).**

| open | 5.18 | R1 | twin |
|---|---|---|---|
| UTG Raise 2 | 54.5 / 37.4 / 0.0 / 8.1 | 53.7 / 38.0 / 0.0 / 8.3 | 0.1 / 0.1 / – / 0.0 (fold, call, all-in larger; 3-bet below 0.05% in every chart) |
| HJ Raise 2 | 47.4 / 43.4 / 0.0 / 9.3 | 30.7 / 58.1 / 0.9 / 10.3 | 3.0 / 3.3 / 0.5 / 0.2 (all larger) |
| CO Raise 2 | 42.2 / 45.2 / 0.0 / 12.6 | 25.1 / 61.3 / 1.2 / 12.5 | 0.5 / 1.1 / 0.1 / 0.7 (all-in inside) |
| BTN Raise 2 | 36.5 / 45.2 / 0.0 / 18.3 | 18.1 / 61.5 / 0.1 / 20.3 | 0.9 / 0.2 / 0.0 / 0.7 (all larger) |
| SB Raise 3 | 37.7 / 44.0 / 0.7 / 17.6 | 13.8 / 69.4 / 0.5 / 16.3 | 1.8 / 0.8 / 0.3 / 1.3 (3-bet and all-in inside) |

**SB against the BB.** After SB limp and BB raise to 3, the SB plays fold / call / all-in. In 5.18 that is
38.2 / 49.0 / 12.8; in R1 it is 12.7 / 65.1 / 22.2. The twin differences are 0.4 / 1.8 / 1.4, so all three moves are
larger.

**The 15 hand classes whose action moved most** (by the size of the move, ties by how often the spot is reached):

| class | spot | action | 5.18 → R1 | twin | |
|---|---|---|---|---|---|
| QTo | first in: HJ | fold | 100 → 0 | 0 | larger |
| T9o | first in: HJ | fold | 0 → 100 | 0 | larger |
| A7o | first in: HJ | fold | 0 → 100 | 0 | larger |
| Q8o | first in: BTN | fold | 100 → 0 | 0 | larger |
| J8o | first in: BTN | fold | 100 → 0 | 33.3 | larger |
| T8o | first in: BTN | fold | 0 → 100 | 0 | larger |
| K7o | first in: BTN | fold | 0 → 100 | 79.4 | larger |
| 87o | first in: BTN | fold | 100 → 0 | 100 | **inside** |
| A3s | first in: UTG | fold | 100 → 0 | 0 | larger |
| 22 | first in: CO | fold | 0 → 100 | 0 | larger |
| K6s | first in: HJ | fold | 100 → 0 | 0 | larger |
| T8s | first in: HJ | fold | 100 → 0 | 95.2 | larger |
| 98s | first in: HJ | fold | 100 → 0 | 0 | larger |
| 87s | first in: HJ | fold | 100 → 0 | 28.6 | larger |
| AJo | first in: SB | limp | 0 → 100 | 0 | larger |

Each of the 15 is a full switch of 100 points. Most are hands at the edge of an opening range flipping between fold and
raise. 14 are larger than the twin difference; 87o on the BTN is inside it (C1 and C2 disagree on it by 100 points).

**What this does and does not say.** The twin difference measures how much the two flop sets alone move a number. A move
larger than it is not explained by the choice of flops. It is still the round-1 chart, and rule F4 says its ranges have
not settled. These moves are not results until round 2 has run and F4 passes.

## Step 6: Stage B, a proposal only (nothing built or solved beyond the three charts E that name the pots)

For each chart:

* its own chart E (pf-5.19-v1, 5.18 rules, no solved values, the same procedure);
* the 8 most frequent heads-up pots that see a flop without an all-in (`tools/pf530.js pots`, unchanged);
* 292 solves a pot: 64 + 64 flopset-5.32-v1 flops and the 164 reference flops.

**Runtime.** Your measured Stage A seconds a solve are taken for the pot of the same kind (limped, raised and called by
the BB, SB raise and BB call, limp and raise). The sum is divided by 6 solves at a time and multiplied by your Stage A
wall factor (1.010). The range is from your fastest Stage A pot (44 s) to your slowest (238 s).

**Untested assumption.** A 40 bb solve is assumed to take as long as a 25 bb solve of the same kind of pot. That has not
been measured. Deeper stacks leave more betting behind, so these solves could take longer.

| chart | chart E | pots | share of deals | solves | estimate on your PC (range) |
|---|---|---|---|---|---|
| six-max 40 bb | 1,500 it, 0.00048 bb | 8 | 31.0% | 2,336 | **about 11.7 hours** (4.9 to 26.0) |
| eight-max 25 bb | 1,000 it, 0.00044 bb | 8 | 27.9% | 2,336 | **about 9.9 hours** (4.9 to 26.0) |
| eight-max 40 bb | 1,900 it, 0.00048 bb | 8 | 24.4% | 2,336 | **about 10.8 hours** (4.9 to 26.0) |
| all three | | 24 | | 7,008 | about 32.4 hours |

The pots:

* **six-max 40 bb:**
  * SB Limp, BB Check, 5.90%;
  * BTN, CO, HJ and UTG Raise 2.2, BB Call 1.2: 5.69%, 4.80%, 4.40% and 4.22%;
  * SB Raise 3, BB Call 2, 3.41%;
  * SB Limp, BB Raise 3.5, SB Call 2.5, 1.53%;
  * UTG Raise 2.2, HJ 3-bet 6.1, UTG Call 3.9, 1.07%. It is a 3-bet pot, a kind Stage A had none of, so it takes the
    middle of your fastest and slowest Stage A pots, 141 s.
* **eight-max 25 bb:**
  * SB Limp, BB Check, 6.90%;
  * BTN, CO, HJ, MP, UTG+1 and UTG Raise 2, BB Call 1: 3.92%, 3.71%, 3.34%, 3.20%, 2.84% and 2.76%;
  * SB Limp, BB Raise 3, SB Call 2, 1.19%.
* **eight-max 40 bb:**
  * SB Limp, BB Check, 3.85%;
  * BTN, CO, HJ, MP, UTG+1 and UTG Raise 2.2, BB Call 1.2: 3.63%, 3.22%, 3.13%, 2.93%, 2.81% and 2.51%;
  * SB Raise 3, BB Call 2, 2.27%.

Details are in `validation/5.33/stageB/stageB.json`. The chart E states were moved beside the archive to keep it under
100 MiB.
