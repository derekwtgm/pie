# EightMax 5.28: measurements and decisions

All rules are in `plan-5.28.json`, written before any measurement of this release (amendments 1 and 2 change no
measurement and no threshold). Proven, tested and untested are kept apart. No percentage of GTO is stated.

## Item 2: Automatic chooses rbes for raked heads-up flop studies (rule trainer-rule-5.28-v1)

* **Evidence (from 5.27, not re-measured):** 5.27 item 14 on rg-hu-flop (heads-up flop, Exact cards, rake 5% capped at
  1 bb). rbes beat translating the plain strategy from 10M deals; the default trainer needed 140M. rbes reached a lower
  exact NashConv than the default trainer at every equal time and every equal number of deals measured, in all five
  seeds, on the development machine and on your PC.
* **The rule (R2_auto):** Automatic chooses rbes when ALL of these hold:
  * native engine; Wide ranges (sampled deals) with external sampling;
  * the study starts on the flop, with Exact cards;
  * cash rules with a rake above 0 and no straddle;
  * exactly 2 players; the largest range holds at least 10 hands;
  * the budget is at most 2,048 MiB.

  Otherwise the 5.22 rule decides as before (R2_default), with a reason that names why rbes was not chosen.
* **What you see:** the reason appears in the form, progress, results and the saved configuration. The rule identifier
  is recorded on cash studies only (amendment 1).
* **Overrides (R2_explicit):** an explicit "Default trainer" always overrides. An explicit "rbes" is now accepted with a
  rake, and outside R2_auto it carries a "not validated" note. A straddle still refuses rbes.
* **Saved studies (R2_kept):** a study saved before 5.28 keeps its trainer, its spec and so its states.
* **Tested here (v528.test.js, 7 tests):**
  * every condition of R2_auto and R2_default, against the 5.27 choices: only raked studies with Automatic or an
    explicit rbes change;
  * plain studies keep their saved bytes;
  * the native spec of a page-made raked flop rbes study trains in mwcli, and its state imports into the page;
  * the default-trainer study refuses that state.
* **Untested:** other rakes, flops and ranges than rg-hu-flop; several threads; the GPU; page-made studies on your PC.

## Item 3: cash chart model cash-5.28-pt-v1, rake factor per pot type

The model is the cash-5.20-v1 tree with the postflop rake growth chosen by the pot type at the flop:

| Pot type | Factor | Source |
|---|---:|---|
| limped | 2.4 | UNRESOLVED in 5.27 (2.561 [2.458, 2.686], all 16 solves stopped at the iteration limit); kept at the table value |
| single-raised | 2.4 | CONSISTENT in 5.27 (button against big blind, at 8 seats, 150 bb and 250 bb) |
| 3-bet (squeezes included) | 1.856 | 5.27 item 11, BTN open, SB 3-bet: 1.856 [1.825, 1.883] |
| 4-bet and more | 2.4 | not measured; every such non-all-in pot is capped at 3 bb with either factor (G3c) |

The model refuses `straddle: true`: straddled charts stay cash-5.20-v1 (item 4).

### Gates

| Gate | Rule | Result |
|---|---|---|
| G3a | with every factor 2.4 it trains to the bytes of cash-5.20-v1 | **PASS**: identical packs at 6 and 8 seats, 100 bb, 100 iterations (also B0 (i), 400 iterations) |
| G3b | every library chart has packed exploitability ≤ 0.002 bb (the 5.20 stop rule) and loads to it | **PASS**: 8×100 0.00169, 8×150 0.00191, 8×200 0.00185, 8×250 0.00192, 6×100 0.00158, 6×150 0.00183, 6×200 0.00175, 6×250 0.00194 |
| reproducible | the 6×100 chart solved again | identical pack |

### R3_first: which library is shown first

* **The rule, written before:** H3 is the most frequent heads-up, no-all-in, called pot whose last raise is an
  in-position 3-bet, taken from the 5.27 chart: **CO raise 2.5, BTN 3-bet 7.5, CO call** (pot 16.5 bb, stack 92.5 bb,
  1.035% of deals).
* **Measurement:** its growth factor g = E[R] / (5% × pot), from 16 flop solves (C5 tree; stop at 0.5% of the pot or
  150 iterations).
* **Pass condition:** the 95% interval of g lies inside [1.656, 2.056].

| | g | 95% interval |
|---|---:|---|
| H3 (CO open, BTN 3-bet, CO call) | **1.855** | [1.817, 1.897] |
| 5.27 3-bet pot (BTN open, SB 3-bet, BTN call), same flops | 1.856 | [1.825, 1.883] |
| ratio H3 / 5.27 3-bet pot (descriptive) | 0.9996 | [0.987, 1.015] |

* **R3_first: PASS.** cash-5.28-pt-v1 (library 5.28) is the cash library shown first. The 5.20 library is one click
  away, labelled.
* **Convergence:** all 16 H3 flops met the 0.5% stop (70 to 90 iterations); none stopped at the limit.
* **Interval method:** cluster bootstrap over the 11 rank clusters of the 16 flops, 4,000 resamples, seed 5280011
  (ratio: 5280012).

### How the ranges change (descriptive, 6 and 8 seats, 100 bb, 5.28 minus 5.20, points)

The 3-bet pot is now raked less postflop, so playing a 3-bet pot is worth more:

| Spot | 6 seats | 8 seats |
|---|---|---|
| opener calls a 3-bet | HJ +4.2, CO +2.3, SB +2.1, BTN +1.5 | UTG +5.4, HJ +4.6, CO +2.4, UTG+1 +1.6, BTN +1.5, SB +1.5, MP +1.0 |
| opener 4-bets | HJ −1.9 | UTG −2.8, HJ −2.0 |
| SB first in: raise / limp | +2.5 / −3.1 | +2.6 / −3.2 |
| 3-bettor facing a 4-bet: call / 5-bet all-in | HJ +2.2 / −1.8, BTN +1.0 / −1.4, CO call −1.2 | MP, UTG+1, HJ, BTN: call +1.2 to +1.6, 5-bet −1.1 to −1.6 |

Every other statistic moves by less than 1 point. In 3-bet pots, 129 of 197 at 8 seats (53 of 76 at 6 seats) hit the
3 bb cap with 2.4; with 1.856, 36 of 197 (16 of 76) do (G3c).

* **Untested:** the 3-bet factor at 150 to 250 bb and at 8 seats; squeezed (multiway) 3-bet pots; other rakes; the
  limped value; 4-bet pots.

## Item 5: thread limit (no measurement)

* **Linux check (plan item 5 tests):** the 5.27 kit's quick steps, run with EIGHTMAX_THREADS=2 on 2 processors and
  without a limit, give the same results: see VALIDATION-5.28.md.
* **Hosted Windows check:** the quick kit under -Threads 2, with every child process's affinity checked, runs in the
  5.28 workflow (WINDOWS-CI-5.28.md, after delivery).
* **Untested:** whether the default (half the logical processors, 12 on your PC) stops the restarts your PC had under
  full load. That depends on its cooling and power limit.
