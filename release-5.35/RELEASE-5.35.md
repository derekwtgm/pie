# EightMax 5.35

5.35 succeeds 5.34 (build `93c7fae24fb09741`). It decides rule F4 of pf-5.31-fs-v1. To do that it builds the round-2
chart R2 from the round-2 values your PC solved in 5.33, then applies the shown-first rule of 5.33 with the gate G534 of
5.34.

**Result: F4 FAILS, so nothing is shown first.**

* **F4:** R2 moved 9.61 points from the round-1 chart R1. The rule asks for less than the twin difference, 3.20 points.
* **F3 passes for R2:** its packed exploitability is 0.00050 bb a hand, against a limit of 0.0015.
* **The page:** the 5.18 chart stays the default for six-max 25 bb. R2 is a third, experimental chart, "5.35 flop
  solves, round 2". R1 stays selectable as "5.33 flop solves, round 1".
* **No round 3:** the plan of 5.33 allows two rounds.

The plan was written and committed (`85dbac2`) after the baseline and before any number of R2 existed. The plan has no
amendment.

**No flop was solved and no PC launcher is needed.** R2 is solved here in about 24 seconds.

## Baseline

5.34 was rebuilt byte for byte from the delivered archive: build `93c7fae24fb09741`, 5 of 5 artifacts identical.

* Self-tests: 17 of 17 exited 0, with no check failed.
* Regression: 1,004 tests, 1,001 passed, 0 failed, 3 skipped (`validation/5.35/baseline-5.34.txt`).

## R2 and the rules

**Preconditions:** all pass. They check that:

* your round-2 zip is the filed one;
* its report is written again byte for byte from the raw files;
* Python recomputes all 2,366 corrections exactly;
* the 7 pots are those F4 called;
* the 5.33 rules are written again byte for byte.

**The chart:**

* R2 was solved twice: the state is identical, and so is `chart-R2.json` apart from its wall time.
* 900 iterations. Exploitability 0.00042 bb a hand; packed, 0.00050.

**F4:** d(R2, R1) = 9.615 points against d(C1, C2) = 3.196, so it **FAILS**. The value is recomputed in Python and agrees
exactly. The largest moves are:

* the small blind's first-in limp, 46.9% → 56.5%;
* the small blind's first-in raise, 38.5% → 29.8%;
* the big blind's call facing an open, 54.1% → 48.9%.

R2 moved back part of the way toward 5.18 on these numbers. The chart has not settled after two rounds.

**Shown first:**

| F1 | F2 | F3 | F4 | F5 | F6 | G534 |
|---|---|---|---|---|---|---|
| pass | pass | pass | **FAIL** | B0 passes | pass | pass |

So nothing is shown first. The details are in CONVERGENCE-5.35.md.

## What changed

* **New library `web/lib_deeplib535.js`:** the chart model pf-5.31-fs-v1-r2 (chart R2), six-max 25 bb only, with
  `first: false` and the reason. `lib_deeplib531.js` (R1) keeps its bytes.
* **The page:** six-max 25 bb offers three charts. R2's note says:
  * which 7 pots use flop-solve values (34.3% of deals);
  * which keep the estimate. UTG Raise 2, BB Call 1 is among them (4.1%), although its retest passed in 5.34;
  * that F4 failed, and by how much.

  R1's note says that round 2 exists.
* **Nothing else changed:** no engine, host, native source, chart model or other library. B0 checks this.

## UTG Raise 2, BB Call 1: a proposal only

The pot could enter a later chart under a new model identifier.

* **Cost, an ESTIMATE:** about 11 hours on your PC (round 2′ about 5 hours, a fresh gate about 6.4 hours), over two
  releases.
* **Expected outcome (a judgement):** under the same two-round rule that chart would most likely fail F4 again. The
  obstacle is the round-to-round movement of the 7 pots already in the chart, not this pot.
* **What would change that:** a different round rule. It is a new decision rule and would need a plan before any
  measuring.

CONVERGENCE-5.35.md, step 6, has the details. Whether to go on is your call.

## Launchers

* **`Run 5.11 to 5.35 validation.bat`:**
  * it covers 5.11 onward, with a new section "5.35";
  * it refuses to start (exit 3) while Stage A, the three-way test, round 2 or the chart check runs.
* **`Allow EightMax programs in Defender.bat`:** unchanged from 5.24.
* **Shipped byte for byte:** the chart-check launcher of 5.34, the round-2 launcher of 5.33 and the 5.32 launchers.
  Their results are filed; they have nothing more to do.

## What has not been run

* Nothing of 5.35 has run on your PC.
* The hosted Windows runner's result is in WINDOWS-CI-5.35.md, written after delivery.

No percentage of GTO is stated.
