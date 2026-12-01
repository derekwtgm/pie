# EightMax 5.20: final development report (Phase 10: cash games)

Build `85e8d7f80087729b`, successor of 5.19 (`eca9799e980fc6c0`).

## 0. The short version

The brief for this phase: *Cash games: rake, a no-ante default, straddles, stacks deeper than 100 bb (depends on
Phase 9).*

| | | Status |
|---|---|---|
| Rake | rule `cash-5.20-v1` in the multiway trainer, the exact evaluators, the JavaScript engine and the heads-up postflop solver (JS, two WebAssembly cores, native; the GPU path refuses rake) | **built**; C1(a), (b), (c), (e), (f), (g) hold; **C1(d) failed as written** |
| Training that knows the rake | the trainers, unchanged, on the raked game | **C2a holds on the river game** (the game it had to hold on); **fails on the grouped flop game with the capped rake** (reported) |
| A no-ante default | the cash chart model and new Multiway cash spots; every existing default unchanged | **built**; its effect on the charts measured (C4(i)) |
| Straddles | 2 bb by the first seat to act, preflop studies of three or more seats; and in the chart model | **built**, tested against hand-written tables and JS against native; **straddled charts never compared with a solve** |
| Deeper than 100 bb | chart model 5-250 bb; a library at 100, 150, 200, 250 bb, 6 and 8 seats | **built**; the rake factor measured at 100 and 200 bb on one pot; 250 bb extrapolated |
| Everything without the new options | rule B0 | integrated checks identical; final chain: B0(a) identity against 5.19 (225 configurations) exit 0; B0(a) identity against 5.19 (every fixture, default and rbes, both stream kinds, one deal and frozen batches) exit 0 (224 of 224 identical); B0(c) chart model without a model and with pf-5.19-v1 against 5.19 exit 0 (54 of 54 comparisons identical (98 s)); B0(d) heads-up solver without rake, JavaScript, wasm-simd, wasm-scalar and native: all 12 spots identical to the 5.19 recording for each (exit 0); B0(d) test_gpu.c emulator, turn spots (turn, turn_icm, turn_c16): 5.19 twice and 5.20 identical (f68b52c57aa28999) exit 0; its flop spots not run; B0(e) fixture generator --check exit 0 (26 identical); B0(f), B0(i) JavaScript engine against 5.19 exit 0 (119 of 119 spots identical (200 JavaScript iterations each)); B0(g), B0(i) training continued across versions exit 0 (counts {"configurations": 25, "compared": 24, "identical": 24, "stopped": 1, "notApplicable": 0, "protocols13": 4, "protocols13Identical": 4} ok True); B0(h) gameHash of every fixture spec against 5.19 exit 0 (82 of 82 specs of 26 fixtures identical) |
| Identity with the 5.19 binary | `tools/identity57.py` and every fixture | 225 of 225 configurations of tools/identity57.py identical to 5.19; every fixture (default and rbes, both stream kinds, one deal and frozen batches): 224 of 224 identical |
| Earlier programs refuse cash objects | rule B1 | **holds**: 430 of 430 runs refused |
| Windows script, launchers, reports | | written; delivery: release-5.20/ of the delivery branch, beside this archive: the ZIP, its identity file, the delivery checksums, the Linux programs and the reports of the hosted runner |
| ZIP and identity file | `validation/5.20/release520.py` (the 5.19 script with the 5.20 names) | about 84 MiB |
| Your PC, the GPU | | **untested** - and 5.11 to 5.19 with it |

What I can stand behind: in the multiway engine the rake rule is the rule written down, JavaScript and native bit
for bit (C1(b)), the independent best response within 8.5e-16 (C1(a)), the invariant at every terminal of 19 test
specs (C1(c)); the heads-up solver's JavaScript and WebAssembly cores share one rake array. The native heads-up solver
has no full-precision route for its rake array or root values; it is checked by the closed-form river spot and by its
exploitability after 100 iterations against the JavaScript core, which passed on Ks7d2c, Qh8s4d and Td6s5s and failed
on Jc9c3h (C1(d)). The chart model's rake after the flop is an
approximation (the growth factor). On the river game with exact cards, training with the rake gives a strategy that
is nearer equilibrium of the raked game, and ignoring a large rake costs about a point of the pot. What I cannot:
that the trainers converge in raked games in general, and that the cash charts are near good play.

## 1. Baseline

The delivered 5.19 archive was extracted and rebuilt before any change: 9 of 9 files identical; its thirteen
self-tests exit 0; its regression suite gave 740 tests, 738 passed, 1 failed, 1 skipped. The failure is the 0.15-second
timing test of 5.3, which failed alone too, as at the end of 5.19; the skip is the read-only folder test, which cannot
work as root. VALIDATION-5.20.md, section 1.

## 2. How the phase ran

* Two design reviews before the plan: 72 issues (46 verified), then 26 on the revision.
* The plan (`validation/5.20/plan.json`) was stamped 2026-11-29T05:24:29Z, before any measurement. The implementation
  had started; nothing had been measured. It has no amendments. I narrowed B0(d) after stamping (the GPU emulator's
  flop spots were not run; its turn spots were, identical to 5.19); this is recorded here and is not an amendment of
  plan.json.
* The rule tables (`source/tests/v520-tables.json`) were written by hand and committed before any rake code (commit
  `94ad0a7`, no code; 30 rake commits after it, all descending from it: `validation/5.20/c1e/commit-order.txt`).
* Five components (native trainer and evaluators, JavaScript engine and interface, heads-up solver, chart model,
  independent checkers) were built in parallel, merged without conflicts, and each reviewed adversarially (5
  reviews). One fix round followed: 6 fix sets, each verified. The work was interrupted twice; no committed work was
  lost.
* Before delivery, an audit of the packed archive against the evidence found errors in the first draft of these
  reports (among them the C4 counts, the deals of the long flop diagnostic, the number of self-test specs, and the C2
  training seconds the plan requires). They are corrected; no rule changed and no measurement was repeated
  (CONVERGENCE-5.20.md, section 8).

## 3. What was built

* **`native/cash520.hpp`**: protocol-5 specs, the rake at every terminal (`Rules::potsRaked`), the straddle root, the
  cash magics and headers, the refusals; `mwcli --selftest520`.
* **JavaScript**: the same rule in `EM.potLayers` (bit for bit with native), `cfg.cash`, the cash checkpoint engine,
  the raked reports, the Cash game box of the Multiway form.
* **Heads-up solver**: rake per terminal in the JS core, both WebAssembly cores and the native solver; `EM8SOL3`
  saves; the GPU refused for raked solves; the Rake fields and the Cash deep preset.
* **Chart model `cash-5.20-v1`** in `web/lib_deep.js`; the library `web/lib_deeplib520.js`; the Preflop source Cash
  100–250bb with a custom form; `tools/gen_deep520.js`, `tools/pf520.js`.
* **Checks**: the independent best response with its own rake (`tools/independent_br48.py`); `tools/c1a520.py`,
  `c1d520.js`, `js520_identity.js`, `chart520_identity.js`, `hu520_bits.js`, `continue520.py`, `oldprograms520.py`,
  `c4charts520.sh` and `c4_520.js` (the C4 charts and comparisons); seven test files `tests/v520_*.test.js` (native,
  js, hu, chart, py, win, c4); `validate_windows520.ps1` (36 sections) and two launchers.
* The 5.19 bug of the Preflop tab (a custom 15–100bb solve made `renderDeep` throw) is fixed.

## 4. Rules written before measuring, and their outcomes

| Rule | Outcome |
|---|---|
| B0: without the new options, 5.20 is 5.19 | **holds** in every integrated check (VALIDATION-5.20.md, section 2); final chain: B0(a) identity against 5.19 (225 configurations) exit 0; B0(a) identity against 5.19 (every fixture, default and rbes, both stream kinds, one deal and frozen batches) exit 0 (224 of 224 identical); B0(c) chart model without a model and with pf-5.19-v1 against 5.19 exit 0 (54 of 54 comparisons identical (98 s)); B0(d) heads-up solver without rake, JavaScript, wasm-simd, wasm-scalar and native: all 12 spots identical to the 5.19 recording for each (exit 0); B0(d) test_gpu.c emulator, turn spots (turn, turn_icm, turn_c16): 5.19 twice and 5.20 identical (f68b52c57aa28999) exit 0; its flop spots not run; B0(e) fixture generator --check exit 0 (26 identical); B0(f), B0(i) JavaScript engine against 5.19 exit 0 (119 of 119 spots identical (200 JavaScript iterations each)); B0(g), B0(i) training continued across versions exit 0 (counts {"configurations": 25, "compared": 24, "identical": 24, "stopped": 1, "notApplicable": 0, "protocols13": 4, "protocols13Identical": 4} ok True); B0(h) gameHash of every fixture spec against 5.19 exit 0 (82 of 82 specs of 26 fixtures identical). Narrowed: the GPU emulator ran the turn spots only, not the flop spots (about an hour each) |
| B1: earlier programs refuse every cash object | **holds**: 430 of 430 runs of 5.10-5.19 refused, nothing written; the 5.19 page refuses all 6 cash checkpoint and archive files; the 5.19 host refuses `EM8SOL3` |
| C1(a) independent best response with its own rake | **holds**: within 8.5e-16 (required 1e-9) on five raked games; sum of policy values = pot0 - E[R] |
| C1(b) JS = native | **holds**: 12 bit-identity tests, raked bases 1/3/4, straddled 3/4, both directions |
| C1(c) the invariant at every terminal | **holds**: `--selftest520` 105 of 105 |
| C1(d) the heads-up cores against each other | **FAILED as written**: 81 of 84 checks (section 5) |
| C1(e) tables before code | **holds** |
| C1(f) translation exact | **holds**: 225 of 225; 45 identity translations reproduce the bits |
| C1(g) round trips | **holds** in the 5.20 tests |
| C3 cost of rake per deal | **not noticeable** in any game (medians 0.976 to 0.995, all within 0.97 to 1.03, so by rule C2 equal deals are equal time) |
| C2a training with the rake is better at equal time (equal deals, by C3), and still falling | **holds on ot-river** (required), and on ot-turn A and B and ot-flop B; **fails on ot-flop A** (reported, not required) |
| C2b cost of ignoring the rake (ot-river) | rake A **SMALL** (0.30-0.31 points), rake B **LARGE** (1.00-1.02) |
| C4 how the charts change | every comparison compared: 2 to 26 changes per comparison over the plan's statistics (CONVERGENCE-5.20.md, section 5) |
| C5 the chart model at depth | growth 2.432 (100 bb) and 2.419 (200 bb), table 2.4; distances descriptive |
| D the library ships only charts at 0.002 bb or less that load to their value | packed exploitability 8x100 0.00176, 8x150 0.00183, 8x200 0.00149, 8x250 0.00169, 6x100 0.00163, 6x150 0.00184, 6x200 0.00188, 6x250 0.00199 bb per hand (seats x depth), each at most 0.002 and each loading to its recorded value |

Because C2a held on ot-river, raked training ships without the "experimental: did not pass C2a" mark the plan
prescribed for a failure there.

## 5. The two failures, and what was found after the measurement

**C1(d).** The rule bounded the difference between two cores' exploitability after 100 iterations with rake by twice
their difference without rake, plus 1e-4 points. It failed on Qh8s4d, JavaScript against both WebAssembly cores
(5.57e-3 against a bound of 2 × 3.40e-4 + 1e-4), and on Jc9c3h, native against JavaScript (2.01e-2 against 1.16e-2).
What passed: the shared rake arrays; the root values of the uniform strategy (with "1e-6 P0 per hand" read per unit
of opponent weight; read literally on the raw sums, Ks7d2c fails by about 10%); the closed-form river spot, every core
within 0.015.

*Diagnosis, after the measurement (`validation/5.20/diagnostics/c1d`; it changes no verdict):* JavaScript and
wasm-simd agree to within 7e-5 points after one iteration (2.0e-6 to 6.7e-5, raked and unraked), then drift apart in both games, by
up to 0.16 points without rake and 0.47 with it. The unraked difference at exactly 100 iterations, the rule's
yardstick, is an accidentally small number (3.4e-4 on Qh8s4d). My reading: single against double precision, amplified
by the iterations. The drift appears without rake too, so its size at 100 iterations is no evidence of a raked-path
defect; but the largest raked difference is larger than the unraked one on three of the four presets (Ks7d2c 0.281
against 0.015, Qh8s4d 0.466 against 0.125, Td6s5s 0.074 against 0.051), so the diagnosis does not show that the rake
path adds nothing (CONVERGENCE-5.20.md, section 4.2). The native-against-JS failure was not traced the same way. The
rule was badly chosen; I leave it failed, and its cause unresolved.

**C2a on ot-flop, rake A.** At 10,000,000 deals the strategy trained without rake had NashConv 4.08 to 4.20 points in
the raked game, the raked strategy 4.67 to 4.93, in all five seeds; both fell from 1,000,000 deals.

*Diagnosis, after the measurement (`validation/5.20/diagnostics/flop`; it changes no verdict):* the evaluation is right
(the independent best response agrees on the raked flop game `rg-hu-flop` within 4.3e-16); the same direction appears
with exact cards on ot-flop and on `rg-hu-flop` at 10,000,000 deals; trained further on `rg-hu-flop` (one seed,
counter-based streams) the raked strategy is lower at 140,000,000 deals in all (0.170 against 0.200 chips) and at
440,000,000 (0.097 against 0.155), while the plain strategy's NashConv in the raked game stays above its value in its
own game (0.181 and 0.102). My reading: raked training converges more slowly on flop games, for which no guarantee
exists; I found no defect. One game and one seed past 10,000,000 deals is a diagnosis, not a measurement.

## 6. Proven, tested, untested

* **Proven:** the allocation invariants of the rule (by construction); NashConv >= 0, and = 0 exactly at a Nash
  equilibrium of a raked game, with per-seat gains that are exact best-response gains; the equilibrium of the
  closed-form river spot; an all-in pot's chart rake is the rule's (g = 1). MATHEMATICAL-VALIDATION-5.20.md.
* **Tested:** everything under B0, B1 and C1 to C5 above.
* **Untested:** CFR convergence on raked games beyond C2a; the chart model's estimate at 150-250 bb (at 100 and 200 bb
  it was only described, C5(a), no verdict) and on every pot but button against big blind; the growth factor on 3-bet,
  4-bet, limped, three-way and straddled pots and on eight seats; straddled charts against any solve; base-1 cash trees
  with unequal earlier contributions; **your PC, an NVIDIA GPU, more than 4 processors, the interface on Windows.**

## 7. Decisions I made that are yours to overrule

1. **The rake rule's choices** (RELEASE-5.20.md, section 1): proportional from every layer, one cap per hand, exactly
   rate × T, every end of a postflop-start study raked. Rooms that rake the main pot first or round to 0.5 bb would
   need another identifier.
2. **Only a 2 bb straddle by the first seat.** No Mississippi or button straddle, no re-straddle.
3. **In the chart model nobody limps a straddled pot**, and the straddler is sized as a blind. Simpler trees; the
   effect is untested.
4. **The growth factor 2.4 everywhere.** One pot was measured; I applied it to every pot and to eight seats rather than
   guess other numbers. A custom rate or cap reuses it.
5. **The library is 5% capped at 3 bb only.** Other rakes: the custom form.
6. **The cash charts are a separate source**; the tournament charts stay first where they were.
7. **No GPU for raked heads-up solves**: the settings turn the GPU off for a raked solve and the processor solves it
   (gpu.c and the kernels are unchanged).
8. **The 5.19 import defect** (tour-5.15 and satellite studies from the page on the desktop host) is documented and
   not fixed in 5.20; it is a separate change to code of 5.19.
9. **B0(d) was narrowed**: the GPU emulator's flop spots were not run (its turn spots were, identical to 5.19).
10. **The comment at the top of `validate_windows520.ps1` is stale** (the 5.19 script's status paragraph and report
    names). The script writes the 5.20 names that WINDOWS-TESTS-5.20.md lists; it is part of the build's fingerprint,
    so the comment was not changed after validation.

## 8. Unresolved, not done, or not established

* Convergence of raked training on flop games (section 5): one game and one seed past 10,000,000 deals.
* C1(d) as a rule; the native-against-JS drift was not traced.
* The cash charts against any solve of the whole game. The cash model refuses Phase 9's solved values, which are
  still not usable.
* The growth factor beyond one pot and six seats; flop solves above 200 bb.
* From earlier phases, unchanged: ROADMAP.md.

## 9. What to run, and what to send back

WINDOWS-TESTS-5.20.md has the steps. In order of value:

1. `Run 5.20 focused validation.bat`: send `Windows-focused-validation-5.20.json`, `.txt`,
   `Windows-selftest520-5.20.json`.
2. `Run 5.20 Windows validation.bat` (GPU included): `Windows-validation-5.20.json`, `.txt`, the fourteen
   `Windows-selftest*-5.20.json`, `hardware-validation.json`.
3. The three tabs by hand (step 3): tell me if a number differs.
4. Optional: the growth factor on eight seats on your processor (step 4).
5. Still open: the 5.13 `rbes` kit; `Run 5.14 equal-time comparison.bat`; the 48-flop round of 5.19.
