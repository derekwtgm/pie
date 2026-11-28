# EightMax 5.19: the preflop model with solved values, what is defined and what follows

Build `eca9799e980fc6c0`. Identifier `pf-5.19-v1`. Source: `web/lib_deep.js` (the model), `web/lib_postflop.js` (the flop
solver; one function added, `evalRoot`), `tools/pf519.js` (the rounds).

## 1. The game the chart model solves

The model is a preflop-only game: betting before the flop under fixed rules, and a number for every way the betting
can end. It is solved by vector CFR over the 169 hand classes with pairwise card removal. Its "exploitability" is
the sum, over all decisions, of what a hand class could gain by its best action there, in bb a hand. Two things
follow and one does not.

* A chart is a near-equilibrium **of the model**, to the stated number (0.002 bb here).
* The terminal numbers are the model. Change them and the equilibrium is of another game.
* It does **not** follow that the chart is near an equilibrium of poker. That depends on the terminal numbers, and
  for the multiway ones nothing has ever been checked.

## 2. The rules of `pf-5.19-v1`

Stated in RELEASE-5.19.md. Every line of the 5.18 tree is a line of the new tree (tested: all terminal lines of the
100 bb tree). With `maxIn: 3, cold: false` and no solved value the tree, and every number of the solve, is that of
5.18 (tested: equal packed strategies and exploitability).

**Four players.** For a pot layer with eligible players E, the share of hand h of player a is

    f / (f + sum over b in E, b != a, of (1 - s_ab(h)) * g_b),     f = product over b of s_ab(h)

where s_ab(h) is h's share against b's range (all-in: exact equity; otherwise the estimate) and g_b is b's mean
share among the rest of E (for one other player c: the mean of s_bc; for two: the three-way rule applied to the
means). For three players this is the rule of 5.18. It is an estimate with no derivation behind it: the shares of
the players need not add to one, exactly as in the three-way rule. **No multiway pot was solved in this release.**

## 3. Solved values

For a heads-up pot T that sees a flop, with players a and b:

* reference ranges r_a, r_b: the ranges with which the previous round's chart reaches T;
* u_a(h): the pot share of class h of player a from flop solves of T with those ranges, averaged over the flops
  (weights of the flop classes) and over the combinations of h that fit the flop, against b's reference range:
  0.5 + (chips won by h against r_b, counted from half the pot) / (pot * mass of r_b that h does not block);
* e_a(h | r): the estimate's pot share of h against a range r of b;
* correction c_a(h) = u_a(h) - e_a(h | r_b), stored with four decimals.

The chart then uses, for any range r of b in the solve: **value = e_a(h | r) + c_a(h)**, times the pot, added to
the chips behind.

**(a) At the reference ranges the value is the solved one.** By construction e + c = u when r = r_b. Tested: with
all corrections zero the solve is unchanged to the byte; with one class corrected by +0.1 only that class's value
moves, by a positive amount of at most 0.1 pot.

**(b) At a fixed point of the rounds the estimate cancels.** If round r's chart reaches T with the reference ranges
it was built from, every value at T is u. The rounds here did **not** reach a fixed point (CONVERGENCE-5.19.md,
section 3), so the charts with solved values still contain the estimate's slope and, more importantly, the noise
of u.

**(c) Away from the reference ranges the game is no longer zero-sum at T.** e is zero-sum pair by pair; c is a
function of the hand alone, so the two players' corrected values add to the pot only at the reference ranges. CFR
does not need zero-sum (the ICM model is not zero-sum either), but its guarantees are weaker, and "exploitability"
keeps the meaning of section 1 only.

**(d) Which hands are solved.** A class is in a player's solve range if its reach is at least 0.001 or its value
for the actions leading to T is within 0.5 bb of its best action; classes below 0.01 reach get weight 0.01 in the
solve. Their values are measured against the opponent's true reach (no floor). The floor distorts the solved
strategies slightly; not measured. Classes outside the solve range keep the estimate (c = 0).

**(e) `evalRoot`.** The flop solver's new function returns, for every hand of a player, the sum over opponent hands
of (weight * chips won from half the pot) when both play the solved average strategies. Tested: weighted by the
two ranges the two players' sums cancel (zero sum) to 1e-4 of the pot per unit mass, and the two ranges' pot shares
add to one.

## 4. What the numbers u are, statistically

u_a(h) is a mean over F flops of a quantity that varies strongly from flop to flop: a hand class flops a set on one
board and nothing on the next. With F = 8 the mean absolute difference between two independent estimates of u was
15 to 19 points of the pot (held-out flops), against corrections of 8 to 13 points. So **most of c is noise**, and
a chart solved with it best-responds to noise. That is the content of the failed test, and it is a property of F,
not of the method. The supplement (64 flops, one pot) puts the estimate itself within about 5 points of a 32-flop
reference.

## 5. What does not follow

* That the chart "5.19 rules" is better poker than the 5.18 chart. It solves a game with more options; whether the
  values of the added multiway pots are right is unknown.
* That the rounds would converge with more flops. Averaging helped at 100 bb (1.05 points) and not at 25 bb.
* Anything about limped pots, 4-bet pots, other depths, six seats.
