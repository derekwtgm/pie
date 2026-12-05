# EightMax 5.27

5.27 succeeds 5.26 (build `e9f3f2b92495fd33`): cash repairs and measurements. There is **no change to training**:

* The engine gains a load-time pot check (item 16) and nothing else. With that check satisfied, training produces the
  same bytes as 5.26.
* The chart libraries keep their bytes.
* Existing studies, fixtures, states and checkpoints keep their bytes and their trainer. The one exception is the kind
  item 16 asks to check: a base-1 or base-3 cash spec with unequal earlier contributions, saved before 5.27. It is
  refused with a reason.

The rules of every comparison were written before it ran (`plan-5.27.json`, in this folder, in `source/tools` and in
`release-5.27/`). Each of the four amendments says when it was written, and none changes a rule after its
measurement. The measurements are in CONVERGENCE-5.27.md.

## 1. The rake growth factor beyond one pot (item 11)

5.20 measured g = 2.43 on one pot (6 seats, 100 bb, BTN open, BB call), and the library uses 2.4 everywhere. Measured
again on 16 flops per pot, with a cluster-bootstrap interval:

| Pot | g | R11 against 2.4 |
|---|---|---|
| 8 seats, 100 bb, BTN open, BB call | 2.433 [2.323, 2.551] | CONSISTENT |
| 6 seats, 150 bb | 2.414 [2.311, 2.549] | CONSISTENT |
| 6 seats, 250 bb | 2.428 [2.323, 2.544] | CONSISTENT |
| 6 seats, 100 bb, SB 3-bets, BTN calls | 1.856 [1.825, 1.883] | **DIFFERS** |
| 6 seats, 100 bb, SB limps, BB checks | **waits for your PC** (each flop solve needs about 7 GB; amendment 4) |

The library is not changed. A growth factor that depends on the kind of pot would be a new chart model, and that
decision is yours.

## 2. The postflop estimate at cash depth (item 12)

The fitting method of 5.26 was applied to the 100 bb button-versus-big-blind pot with rake. The target is the solved
share with the rake taken out.
* **Rule P0:** the family contains the cash chart's estimate exactly. It passes.
* **The pipeline:** ran end to end on two flops.
* **The verdict (R12_1, 164 flop solves):** waits for your PC, in `Run 5.27 cash checks on this PC.bat`.

## 3. Straddled charts (item 13)

* **(a) Against a solve:** the most frequent straddled pot was solved on 16 flops. The estimate's error there (6.68
  points) is not shown to be worse than in the reference pot (8.47): the result is UNRESOLVED, D = −1.79 points with
  an interval of [−3.63, 3.26].
* **(b) What "nobody limps a straddled pot" costs:** the new measurement model `cash-5.27-sl-v1` lets the blinds limp.
  * Cost: 0.0030 bb a hand at 6 seats and 0.0021 at 8: **SMALL**.
  * Where it comes from: the small blind never limps. The big blind calls the straddle 16% of the time.

## 4. Raked flop convergence (item 14)

The 5.20 diagnosis, repeated on five seeds and both trainers, with the 5.20 values reproduced exactly:

* **Default trainer:** training with the rake pays from 140M deals on (raked better in all five seeds at 140M and
  440M). Below that, translating the plain strategy is better.
* **rbes:** raked is better at 10M and 40M. At the training time of default's 40M rung, rbes is lower in all five
  seeds.
* **On your PC:** the 140M and 440M rungs of rbes.

## 5. Raked heads-up solves at full precision (item 15)

The full-precision check of 5.21 was extended to raked solves, with a rule suited to a game that is not constant-sum:
the best response is never below the policy's value, and the cores agree on both players' values and on the rake. The
check covered two rakes, four presets and nine cores, the Windows program under Wine included: **8 of 8 agree.**

## 6. The pot check (item 16)

A base-1 or base-3 cash tree with unequal earlier contributions now carries those contributions (`potInputs`). The
loader rebuilds every terminal's pots from them and refuses a tree that does not match. A spec of that kind saved
before 5.27 is refused with this reason: "the earlier contributions are not in the spec (written before 5.27): open
the spot in the 5.27 page to rebuild it (potInputs)". The studyId does not change.

## 7. Windows validation

* **The script:** `validate_windows527.ps1` runs every section of 5.26 plus "5.27".
* **The launcher:** "Run 5.11 to 5.27 validation.bat" (`launchers/make_script527.py`).
* **The PC kit:** "Run 5.27 cash checks on this PC.bat" (`source/tools/kit527`, `source/tools/pc527.js`).
  * It is resumable, and runs at most 6 flop solves at a time.
  * It calibrates on an idle machine first.
  * Node.js is pinned by its SHA-256.

No percentage of GTO is stated anywhere in this release.
