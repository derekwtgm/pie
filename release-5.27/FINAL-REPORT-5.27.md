# EightMax 5.27: final report

5.27 is a new build (`d3f1902d4b844639`): cash repairs and measurements. **No change to training.**

* The only change to the engine is a load-time check (item 16). With that check satisfied, training produces the same
  bytes as 5.26 (B0 (j)).
* The chart libraries keep their bytes. The chart model gains `cash-5.27-sl-v1`, used for measurement only.
* Your studies, fixtures, states and checkpoints keep their bytes and their trainer, with one exception. A cash study
  of base protocol 1 or 3 with unequal earlier contributions, saved before 5.27, is **refused with a reason**, because
  it cannot be checked. Opening the spot in the 5.27 page rebuilds it.

## The six items, by the rules written before the runs (plan-5.27.json, four amendments)

| Item | Result |
|---|---|
| 11. Rake growth factor beyond one pot | The table value is 2.4. **CONSISTENT** at 8 seats (2.433), 150 bb (2.414) and 250 bb (2.428). **DIFFERS** in the 3-bet pot (1.856 [1.825, 1.883]: the library overcharges the postflop rake there by about 0.57 bb, 2.7 points of the pot). Limped pot: **waits for your PC** (a solve needs about 7 GB; two at a time did not fit in this machine's memory, amendment 4) |
| 12. Postflop estimate at cash depth (fit-5.26-v1) | Rule P0 **passes** (1.7e-16), and the pipeline runs end to end. **R12_1 waits for your PC** (164 flop solves) |
| 13. Straddled charts | (a) Against a solve: **UNRESOLVED** (D = −1.79 points, interval [−3.63, 3.26]). (b) "Nobody limps a straddled pot" costs **0.0030 bb a hand at 6 seats and 0.0021 at 8: SMALL** (above the 0.002 tolerance, far below 1 bb per 100 hands). Almost all of it is the big blind's right to call the straddle |
| 14. Raked flop convergence, 5 seeds, both trainers | Default trainer: plain is better at 10M and 40M deals, raked is better at 140M and 440M in all five seeds, so **a raked flop needs 140M deals**. rbes: raked is better at 10M and 40M. **At equal time (default's 40M), rbes is LOWER in all five seeds.** rbes beyond 40M waits for your PC |
| 15. Raked heads-up solves at full precision | **8 of 8 agree** (rakes A and B, four presets, nine cores), by a rule for a game that is not constant-sum: A1r is a theorem, A4 is empirical. Largest difference between cores: 0.0034 points of the pot |
| 16. Pot check for base-1 cash trees with unequal earlier contributions | **Added.** The spec carries the earlier contributions, and the loader rebuilds every terminal's pots from them. Old specs of that kind are refused with a reason |

## Proven (holds by construction or by exact comparison)

* **Item 16:** a spec whose terminal pots do not follow the cash rules from its earlier contributions is refused. The
  regression suite checks this with a terminal changed by 0.5, contributions swapped between seats, a wrong number of
  seats and a negative common pot. With `potInputs`, the study trains to the same bytes as 5.26.
* **Item 15, A1r:** at every core, checkpoint and player, the best response is at least the policy's value. This holds
  everywhere; a violation would have proved a defect.
* **Item 12, P0:** at the 5.18 parameters the fitted family equals the cash chart's estimate (1.7e-16 over 338
  classes).
* **Reproduced:** 5.20's diagnosis of the raked flop (gate G14, all four rungs) and the ref100 solve (gate G0).
* **Nothing that existed behaves differently.** Every source file outside the listed changes is the 5.26 file. Every
  B0 comparison against the rebuilt 5.26 programs is identical (VALIDATION-5.27.md).

## Tested here (development machine, Wine, hosted Windows runner)

* **Items 11, 13, 14 and 15:** measurements on this machine, with the statistics of CONVERGENCE-5.27.md.
* **Item 12:** the pipeline on two flops (not a verdict).
* **The PC kit:** ran end to end here in quick form. The hosted Windows runner ran it too: WINDOWS-CI-5.27.md,
  beside the archive.
* **Self-tests, regression suite and reproducible build:** VALIDATION-5.27.md.

## Untested on your hardware

* **Your PC:** everything on it (Windows 11, i7-13700F, 16 GB, RTX 4060 Ti). Neither 5.26 nor 5.27 has run there.
* **The verdicts that wait for your PC** (`Run 5.27 cash checks on this PC.bat`, about 16 to 27 hours, resumable):
  * item 12, rule R12_1;
  * item 14 for rbes at 140M and 440M deals: R14_1 and R14_2 for rbes, and R14_3 beyond default's 40M rung;
  * item 11, rule R11, for the limped pot (16 flops, one at a time).
* **Run time:** estimated from this machine, not measured on yours.

## Decisions for you (nothing was changed)

* **The growth factor:** a value that depends on the kind of pot (about 1.86 for 3-bet pots) would be a new chart
  model with its own identifier and a new library.
* **The big blind and the straddle:** whether straddled charts should let the big blind call the straddle (worth
  0.003 bb a hand by item 13 b).

## What to run

WINDOWS-TESTS-5.27.md:

1. `Run 5.11 to 5.27 validation.bat`. Send back `EightMax-5.27-results.zip` and the exit status.
2. `Run 5.27 cash checks on this PC.bat`. Send back `EightMax-5.27-pc-results.zip`.

`Allow EightMax programs in Defender.bat` is unchanged. Run it first if Defender removes or blocks a program.

No percentage of GTO is stated anywhere in this release.
