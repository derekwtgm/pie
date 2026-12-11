# EightMax 5.35: rule F4 of pf-5.31-fs-v1, decided

**Result: rule F4 FAILS.**

* The round-2 chart R2 moved **9.61 points** from the round-1 chart R1.
* Rule F4 asks for less than **3.20 points**: the difference between the twin charts C1 and C2, which were built from
  independent flop sets.
* Rule F3 passes for R2: its packed exploitability is **0.00050 bb a hand**, against a limit of 0.0015.
* G534 passed in 5.34, but the shown-first rule needs every rule to pass.

**So nothing is shown first.** The 5.18 chart stays the default for six-max 25 bb.

* R2 is offered as a third, experimental chart, "5.35 flop solves, round 2". Its note says that F4 failed and by how
  much.
* R1 ("5.33 flop solves, round 1") stays selectable, as in 5.33.
* There is no round 3: plan-5.33.json allows at most two rounds.

No flop was solved for 5.35. R2 is built from the round-2 values your PC solved in 5.33, and was solved here in about
24 seconds.

## Order of work

1. **Baseline:** the delivered 5.34 archive was rebuilt byte for byte, and its self-tests and regression suite were
   run.
2. **Plan:** `plan-5.35.json` was committed next (`85dbac2`). That was before the R2 correction table was written,
   before R2 was solved, and before any number of R2 was known. The plan has no amendment.
3. **R2:** then, in this order:
   * the preconditions;
   * the table;
   * the two solves;
   * the rules;
   * the decision;
   * the library.

## Step 1: the preconditions

| check | result |
|---|---|
| P1: the round-2 zip is the filed one | **pass**, SHA-256 `d54f8431…` |
| P1: `tools/pf533r.js report`, unchanged, on its raw files writes `round2-values.json` byte for byte | **pass**, and so do `round2-report.json` and `summary.txt` |
| P2: the corrections recomputed independently in Python from the raw `num` and `den` | **pass**: 2,366 class values compared, 0 differ; u agrees exactly (largest relative difference 0); no class lies within 1e-6 of a rounding boundary |
| P3: the 7 pots of round 2 are the 7 pots F4 called in 5.33 and the corrected pots of R1 | **pass** |
| P3: each round-2 kit record equals `references()` on the R1 state | **pass**: the whole records are identical |
| P4: `tools/pf533.js rules`, unchanged, on the 5.33 charts writes the 5.33 `rules.json` byte for byte | **pass** |

Records: `validation/5.35/chart/pre.json` and `p2.json`.

## Step 2: the chart R2

**The table:** `tables-R2.json` holds the corrections of your round-2 values for the 7 pots, in R1's layout. Every
corrected pot of R1 was called for round 2, so no round-1 correction remains in R2.

**How much the corrections changed** (reported, not deciding). Each figure is the mean absolute correction, weighted by
share and reach at R1's ranges, in points of equity share:

| pot | correction in R1 | correction in R2 | change, R2 against R1 |
|---|---:|---:|---:|
| BTN Raise 2, BB Call 1 | 5.15 | 4.31 | 3.10 |
| CO Raise 2, BB Call 1 | 5.21 | 4.92 | 2.78 |
| SB Limp, BB Check | 8.09 | 5.37 | 7.19 |
| SB Raise 3, BB Call 2 | 6.84 | 6.35 | 7.70 |
| HJ Raise 2, BB Call 1 | 5.08 | 4.41 | 2.67 |
| SB Limp, BB Raise 3, SB Call 2 | 9.26 | 5.73 | 9.24 |
| UTG Raise 2, SB Call 1.5 | 13.72 | 5.61 | 13.45 |

At R1's ranges, every pot's correction is smaller than at chart E's ranges. The pots where the small blind acts changed
the most.

**The solve:** `tools/pf533.js chart`, unchanged, used the procedure of every chart of 5.33.

* **Result:** 900 iterations. Exploitability 0.00042 bb a hand; packed, 0.00050.
* **A second solve, into another folder:** the state is byte for byte the same, and `chart-R2.json` is byte for byte
  the same apart from its wall time (23.8 s and 22.9 s). The two solves therefore give a verdict.
* **Kept files:**
  * `validation/5.35/chart/chart-R2.json`;
  * the state, `chart-R2.state` (SHA-256 `0a99a5f4…`, recorded in `same.json`). It is delivered beside the archive,
    because with it the archive would pass the 100 MiB limit.

## Step 2: rule F4

`tools/pf533.js rules`, unchanged, ran on the folder with C1, C2, R1 and R2. The distances were then recomputed in Python
from the stored vectors, and agree exactly (`dcheck.json`).

| distance (largest difference over the 30 chart numbers, in points) | value |
|---|---:|
| d(C1, C2): the twins, the limit of F4 | 3.196 |
| **d(R2, R1)** | **9.615** |
| d(R1, 5.18) | 28.892 |
| d(R2, 5.18) | 20.139 |

**F4 FAILS:** 9.615 is not less than 3.196. The margin is −6.42 points.

**What moved** (reported, not deciding). The largest moves are the small blind's first-in split and the big blind's
call:

| chart number | 5.18 | C1 | C2 | R1 | R2 |
|---|---:|---:|---:|---:|---:|
| SB first in: limp % | 60.22 | 47.10 | 44.33 | 46.88 | **56.50** |
| SB first in: raise % | 9.63 | 36.47 | 39.67 | 38.52 | **29.77** |
| BB facing an open: call % | 39.67 | 52.96 | 52.42 | 54.06 | **48.86** |
| BB facing an open: 3-bet % | 12.00 | 14.08 | 14.50 | 14.27 | 12.82 |
| BTN first in: raise % | 39.74 | 41.70 | 41.42 | 41.41 | 39.85 |

Node by node (`changes-R2-R1.json`), 29 of the 34 node actions with any weight moved more from R1 to R2 than the twins
differ. The largest are:

* the small blind's limp, up 9.6 points;
* the big blind facing a small blind raise to 3: folds 13.8% in R1 and 32.7% in R2;
* the small blind facing a raise to 3 after limping: folds 12.7% in R1 and 26.9% in R2.

**What this means, plainly.**

* R1 moved the ranges a long way from where Stage A measured the values.
* Measured again at R1's ranges, the values pull R2 a good part of the way back toward 5.18 on these numbers.
* So the chart has not settled after two rounds.
* Two rounds cannot tell whether a third would settle or swing back again, and the plan allows no third round.

F4 exists for this case. A chart whose values depend this much on its own ranges is not shown first.

## Step 2: rule F3

R2's packed exploitability in its own model is **0.00050 bb a hand**. The limit is 0.0015, so **F3 PASSES**. In 5.33,
C1 was 0.00074, C2 0.00059 and R1 0.00073.

## Step 3: shown first?

The rule is unchanged from plan-5.33.json, with the gate G534 of plan-5.34.json. R2 is shown first only if F1 to F6 and
G534 all pass.

| rule | result |
|---|---|
| F1 | PASS on 7 pots (5.33); UTG Raise 2, BB Call 1 failed it and keeps the estimate |
| F2 | PASS (5.33) |
| F3 | PASS for R2 (0.00050) |
| **F4** | **FAIL** (9.615 against 3.196) |
| F5 | B0 of 5.35 (VALIDATION-5.35.md, section 2) |
| F6 | PASS (5.33) |
| G534 | PASS (5.34) |

**R2 is not shown first.** `validation/5.35/chart/decision.json` gives the reason: "rule F4 failed: the round-2 chart
moved 9.61 points from round 1, not less than the twin difference 3.20".

## Step 4: the library and the page

* **`web/lib_deeplib535.js`:**
  * `EM.DEEP_LIB535`, model `pf-5.31-fs-v1-r2`, engine model `pf-5.19-v1`, six-max 25 bb only, 8 pots;
  * `first: false`, with the reason above;
  * its chart decodes to `chart-R2.json`'s packed data, character for character.
  * `lib_deeplib531.js` (R1) keeps its bytes.
* **The page offers three charts for six-max 25 bb:**
  * "5.18" (shown first);
  * "5.33 flop solves, round 1 (experimental)";
  * "5.35 flop solves, round 2 (experimental)".
* **R2's note says:**
  * which 7 pots use flop-solve values, 34.3% of deals in R2;
  * that UTG Raise 2, BB Call 1 (4.1%) keeps the estimate, though its retest passed in 5.34;
  * that every other pot that sees a flop without an all-in also keeps the estimate (5.3%);
  * the round;
  * that F4 failed, and by how much.
* **R1's note** says it is round 1 and that the round-2 chart exists.
* A choice made earlier on the page is kept.
* A browser check (Chromium) passed 17 of 17 (`validation/5.35/ui535.json`).

## Step 5: R2 beside 5.18 (reported, not deciding)

`tools/pf533.js changes`, unchanged (`changes.json`):

* **Small blind first in:** fold 17.7% → 13.7%, limp 60.2% → 56.5%, raise 9.6% → 29.8%, all-in 12.4% → 0.0%.
* **The big blind facing an open from the button:** folds 36.5% → 24.4% and calls 45.2% → 57.9%. Facing the cutoff, it
  calls 45.2% → 57.1%.
* **The first-in raises of UTG to the button** stay within 1 point of 5.18.

## Step 6: UTG Raise 2, BB Call 1 (proposal only, nothing built)

The pot passed its retest in 5.34 at R1's ranges, against refset-5.34-v1. By plan-5.34.json, it may be corrected only
in a later chart under a new chart model identifier. pf-5.31-fs-v1 and pf-5.31-fs-v1-r2 are not changed.

**What such a chart would need, under the rules used so far:**

1. **Twins C1′ and C2′ with 8 corrected pots.** Their values would come from set 1 and set 2 at chart E's ranges. Those
   values already exist for all 8 pots: Stage A covered 6 of the 7 corrected pots and this one, and item 11 of 5.32
   covered the seventh, the BTN pot. So the twins, R1′, F2 and F3 would be built here, with no solve on your PC.
2. **Round 2′:** the pots F4 calls, solved again at R1′'s ranges. At most 8 pots × 128 solves, 1,024 solves.
3. **A gate like G534 at R1′'s ranges,** on a fresh reference with a new seed: 8 × 164 = 1,312 solves.
4. **F4 on R2′ against R1′,** with at most two rounds, and the shown-first rule with that gate.

**What it would cost, as an ESTIMATE:**

* Round 2′: about 5 hours on your PC (from round 2 of 5.33: 896 solves in 4.33 hours).
* The gate: about 6.4 hours (from the 5.34 chart check: 1,440 solves in 7.04 hours).
* Together, about 11 hours on your PC, in one launcher or two.
* It would take two releases: one to build C1′, C2′ and R1′ and ship the launcher, and one to file the results and
  decide.

**What I expect, stated plainly** (a judgement, not a computed figure):

* The obstacle is F4, not this pot. The new pot holds 4.1% of deals. The 7 pots that already failed F4 by a factor of
  three would be in the new chart too, with the same values at chart E's ranges and the same procedure.
* So under the same round rule, the new chart would most likely fail F4 again, and the 11 hours would show nothing
  first.
* A chart that settles would need another round rule. Examples are more rounds, or a damped step between rounds. Such a
  rule is a new decision rule. A plan would have to fix it before anything is measured, and each extra round would cost
  about 5 hours of PC time.

Whether to go on is your call. Nothing of this is built in 5.35.

## Limits

* These rules compare charts in their own model, the pf-5.19-v1 mechanism with the 5.18 rules: at most three players in
  a pot, and no cold 4-bets.
* No chart here is validated against a full solve of the six-player game.
* d is the largest difference over 30 summary numbers of each chart, as F2 defines it; it is not a distance between
  whole strategies.
* No percentage of GTO is stated.
