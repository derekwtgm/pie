# EightMax 5.20: the cash rules, what is defined and what follows

Build `85e8d7f80087729b`. Identifier `cash-5.20-v1`. Source: `native/cash520.hpp` and `Rules::potsRaked` (native), `EM.potLayers`
with its fourth argument (JavaScript), the raked terminals of `web/lib_postflop.js`, `wasm/pf_core.c` and
`native/solver.c`, the cash model of `web/lib_deep.js`. Design: `validation/5.20/DESIGN-5.20.md`.

## 1. The rake rule

At a terminal of a hand, build the pot layers as before but keep them unmerged; an entry with a single contributor is
the uncalled excess and is marked *returned*. Let

    T = sum of the amounts of the entries not returned            (the contested chips)
    R = rate × T, and R = cap if R > cap                           (0 < rate <= 0.25)
    f = (T - R) / T

and pay every entry that is not returned as `amount × f` to its winners (ties split as before), a returned entry
unchanged to its owner. A terminal is not raked (R = 0, the old code path) when the study starts preflop, the hand
ends preflop and one live seat remains; or when T is zero.

**Follows by construction** (and checked at every terminal of 19 specs by `--selftest520`, 105 of 105; `validation/5.20/selftest/selftest520-terminals.txt`):

* **(a) Conservation.** The seats' utilities at a terminal add up to D - R, where D is the chips in the middle at the
  root that no seat counts as its own (pot0 after the flop, the common chips before it): every layer pays out
  `amount × f`, and the sum of the contested amounts times f is T - R. Checked to 1e-12 × max(1, T).
* **(b) 0 <= R <= min(cap, rate × T) < T**, so f lies in [0.75, 1]: no layer is paid out negative, and a winner's
  share of every layer shrinks by the same factor. That is "every winner pays in proportion".
* **(c) The returned excess is never raked**: it is not in T and is paid unscaled.
* **(d) No flop, no drop**: a preflop fold-out takes the old path; a preflop all-in that runs out the board is raked.
* **(e) Folded seats are never charged**: a folded seat wins no layer, and the rake is taken only from what is paid out.
* **(f) One cap per hand**: R is computed once from T, whatever the number of layers or players.

Native and JavaScript compute T, R and f with the same operations in the same order, so they give the same doubles
(C1(b): 12 bit-identity tests). The invariant (a) holds to rounding, not to the bit, and is only checked as such.

## 2. What a raked game is

Without rake a heads-up chip game is constant-sum: the two utilities of a terminal add up to the same number at
every terminal. With rake they add up to D - R, and R depends on how much went in. So **a raked game is general-sum**.
What follows:

* **NashConv** (the sum over seats of what a best response gains against the others' strategies) is defined as before,
  is at least 0, and is 0 exactly at a Nash equilibrium of the raked game. Each seat's gain is an exact best-response
  gain. Proven; the definition does not use constant-sum.
* **"Exploitability"** in the constant-sum sense (how much one seat loses against the other's best response, measured
  from the value of the game) has no meaning when there is no single value of the game. The programs report
  `"exploitability": null` with `raked game: not constant-sum`. The heads-up solver reports
  ((b0 - v0) + (b1 - v1)) / 2 in percent of the starting pot, the average gain from deviating, which is NashConv / 2
  in the same unit; its stop target compares that number.
* **No convergence guarantee.** The trainers (external-sampling MCCFR in the multiway trainer, DCFR in the heads-up
  solver, vector CFR in the chart model) have their guarantee, that the average strategy approaches a Nash
  equilibrium, for two-player constant-sum games (with three or more players there is none even without rake). It
  does not cover a raked game, and nothing else is claimed. C2a
  tests it on three heads-up games; on the flop game with rake A it did not hold at 10,000,000 deals
  (CONVERGENCE-5.20.md, sections 3 and 4).
* A **straddle without rake** keeps a game constant-sum; it changes the root, not the payoffs.

## 3. The closed-form river spot (proven values for C1(d) and the Windows script)

Board 2c4d7h9sJc, pot P = 10, stacks B = 10, one bet of the pot, QhQd for the caller against AsAd and KsTh for the
bettor (one combination each). Rake on a fold: R0 = min(cap, r P) (T = P: the bet comes back unraked). Rake on a call:
R1 = min(cap, r (P + 2B)).

* AA always bets: betting instead of checking gains c (B - R1 + R0) >= 0, since R1 - R0 <= r × 2B < B.
* KT is indifferent between bluffing and checking (it loses any showdown) when the caller calls with
  **c = (P - R0) / (P + B - R0)**: a bluff wins P - R0 when QQ folds (1 - c of the time) and loses B when called
  (c of the time); a check wins 0.
* QQ is indifferent between calling and folding when KT bluffs with **β = B / (P + B - R1)**: against AA a call loses
  B, against a bluff it wins P + B - R1; folding wins 0. AA and KT have one combination each.

| | c | β |
|---|---|---|
| r = 0 | 0.5 | 0.5 |
| r = 0.25, no cap (R0 = 2.5, R1 = 7.5) | 0.428571 | 0.8 |
| r = 0.25, cap 5 bb (R0 = 2.5, R1 = 5) | 0.428571 | 0.666667 |

Every core (JavaScript, both WebAssembly cores, native) is within 0.015 of these after the solve (C1(d)); the Windows
script solves the uncapped case through EightMax.exe.

## 4. The heads-up solver's terminals

Per terminal node, at build time: fold T = P0 + 2 min(c0, c1); showdown or all-in T = P0 + c0 + c1; R = min(cap, rate T).
Values in the half-pot convention: a showdown gives the winner P0/2 + c - R and the loser -(P0/2 + c), a tie -R/2
each; a fold gives the folder -(P0/2 + c_f) and the other P0/2 + c_f - R. Every terminal adds up to -R. (The code
passes them as winner and loser values relative to the tie value, as the ICM branch does.) The
raked terminals are separate functions; the unraked ones are textually unchanged (B0(d): fingerprints identical).
JavaScript computes R in double precision and rounds it once to single; the native solver computes it from its own
single-precision pot and contributions, so its rake array may differ in the last bits, which C1(d) allowed for.

## 5. The cash chart model

The chart model values a pot that sees a flop with an estimate of postflop play. Its rake there:

* **All-in pots:** R = min(cap, rate P), the rule's rake: the board runs out with no further betting (g = 1). Proven.
* **Other pots:** R = min(cap, rate P g, rate (P + k × left)), where k is the number of players in the pot and left the
  second-largest stack behind among them. If the stacks went in, the rule could take at most rate (P + the sum over
  the players of min(behind, left)). This equals rate (P + k × left) when every player in the pot other than the
  deepest has left behind: always in a heads-up pot, and in every pot of the library charts and of the custom form
  (one stack for everyone, no ante). There the model never rakes more than the rule could. When a player other than
  the deepest has less than left behind (possible in a three- or four-way pot with per-seat stacks, or with a
  big-blind ante through `tools/gen_deep520.js --ante bba:A` when the big blind is in the pot), the sum is less than
  k × left and the model can rake more than the rule could. Example: 5% without a cap, g 2.4, a pot of 45 with 85, 10
  and 0 behind: the model rakes 3.75, the rule at most 3.25. Not tested; not used by any chart that ships.
* **Heads-up value:** v = env (base Rb + P tv_lev - R tv01), with tv01 the hand's chance of winning: the rake is paid
  in proportion to the chance of winning, and the two players' values still add to P - R. Three- and four-way pots:
  every layer is scaled by (P - R) / P.
* **A preflop fold-out** is not raked.

**The growth factor g** is defined as g_S = E[R] / (rate P), with E[R] = -(V_oop + V_ip) from flop solves of the
button's open called by the big blind (half-pot convention: every terminal adds to -R). It is a model parameter: a
measured average over one kind of pot, applied to every pot. That the measured pot's g is the right number for a
3-bet, 4-bet, limped, multiway or straddled pot, or for eight seats, **does not follow** from anything here and was
not tested. A chart is a near-equilibrium of the model to its packed exploitability (0.002 bb or less); like the
15-100 bb charts of earlier releases it is not shown to be near an equilibrium of poker.

## 6. The straddle

Seat 0 posts 2 bb at the root (after its ante, more than 2 bb must remain). Root state: price 2, full raise 2, raise
count 0, the first actor seat 1, the straddler last with its option. Hand-written tables check the first actor, the
price, the minimum raise to 4, the option and `noLimp` (`tests/v520-tables.json`); JavaScript and native agree bit for
bit on straddled specs of protocols 3 and 4. In the chart model nobody limps a straddled pot (so the option to check
never occurs there) and the default opens double; that is a simplification of the game, not a property of it.

## 7. Translation and the C2 unit

`--translate` between two studies that differ only in rake requires the same size lists, so the trees are the same
and the mapping is the identity on nodes: 225 of 225 translations of C2 were exact, and 45 identity translations
reproduce the exact-hu bits of the source. The C2 unit 100 × NashConv / 2 / pot0 is the average gain from deviating in
percent of the starting pot; it is a distance from equilibrium of the raked game, not a fraction of any optimum.

## 8. What does not follow

* That any trainer converges on a raked game (section 2).
* That a cash chart is good play at a real table: the estimate was fitted at 25 and 60 bb with an ante, and every cash
  depth lies beyond it; the C5 flop solves put it 8.5 to 8.9 points of the pot from solved values on one pot.
* That straddled charts or eight-seat rakes are right: nothing was compared with a solve.
