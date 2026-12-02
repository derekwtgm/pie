# EightMax 5.22

Successor of 5.21 (build `a03b4ec393af1d3a`). Three items. Existing studies, fixtures, states and checkpoints keep
their bytes and their trainer. Cash games and Phase 9: out of scope (unchanged).

## 1. rbes is the automatic trainer for new studies

Rule P3 of the 5.13 equal-time plan was met on your PC, so a **new** Multiway study now starts with **Trainer:
Automatic**. Automatic chooses **rbes** (Rao-Blackwellised external sampling MCCFR) when all of these hold, otherwise
the **default trainer**, and the first condition that fails is the reason shown:

| | Condition (5.22 plan) | Why |
|---|---|---|
| A1 | the study trains in the desktop host's native engine | the JavaScript trainer has no rbes |
| A2 | Wide ranges (sampled deals) with **external sampling** of the betting | rbes is an external-sampling estimator; with full traversal it does not apply |
| A3 | **Exact cards** grouping | rbes was never measured at equal time with Compact, Ranked or Detailed groups (Detailed: 36 times the time per deal, 38 times the rows in 5.10) |
| A4 | the study starts on the **turn or the river** | the six WIDE games start there |
| A5 | chip EV or ICM; no bounties, satellite field, future hands or cash rules | the WIDE games are chip EV and ICM; bounty and satellite states could not be exchanged with the host under rbes |
| A6 | no DCFR, regret matching+, Latin or stratified deals, representative groups, own-hand or opponent enumeration, terminal baseline or expectation, other opponent exploration | refused by the engine or never measured |
| A7 | a seat holds **at least 10 hands** (after removing the board) | the 5.13 definition of WIDE |
| M1 | strategy budget at most **1,536 MiB** | above it the projected peak memory passes 8 GiB, half of 16 GB (CONVERGENCE-5.22.md 1.3) |

* **Where you see it:** the Multiway form has a *Trainer* setting (Automatic, Default trainer, rbes) and a line under it
  that says which trainer a solve would use and why; every result, the progress line, the saved file's configuration
  and the Quality dashboard (its *Trainer* tile and its export) name the trainer and how it was chosen.
* **Explicit settings win** in both directions. An explicit rbes where it is refused (JavaScript, full traversal,
  cash, bounties, satellite field, refused options) trains with the default trainer and says so; an explicit rbes
  where it runs but was not validated (groups, flop or preflop start, few hands, large budget) trains rbes and says
  "not validated".
* **Old studies don't change trainer.** A study, fixture or file without the setting (everything made before 5.22) is
  a legacy study: default trainer, the spec, study identifier and states of 5.21, byte for byte. A saved 5.22 study
  keeps the trainer it was given (also when opened without the desktop host: an rbes study then refuses to train in
  JavaScript instead of switching trainer). A spec without an estimator key trains with the default trainer.
* **Identity:** an rbes study's spec names `estimator: rbes`; the desktop host derives its own identifier from it
  (as since 5.10), and the page now accepts and hands over states under that identifier. A state continues only under
  the trainer that trained it; 5.21 refuses a 5.22 rbes state ("belongs to a different study").
* **In practice:** with the form's Automatic *traversal*, small native turn and river trees use full traversal, where
  rbes does not apply; choose *External sampling* (or a tree too large for full traversal) to get rbes.

## 2. Does the lead hold for longer runs? A kit for your PC

`Run 5.22 rbes long comparison.bat` (about 3.6 hours, six runs at a time, resumable), `... 64 s only.bat` (about 45
minutes) and `... quick trial.bat`. The 5.13 comparison extended to 64 s and 256 s on the six WIDE games, same seeds,
one thread, 64-bit streams, paired ln-ratio with Student-t intervals. The rule and the **withdrawal rule** were written
before any run: rbes worse on any WIDE game at 64 s or 256 s (or at the table limit alone) withdraws the automatic
choice in the next release. It starts with a self-check: 12 values that must equal the 5.13 Linux build bit for bit.

## 3. Six-max position names

One table names seats everywhere (preflop charts, push/fold, the Multiway form and explorer, the Study tab, the
Quality dashboard and its export, mwcli's exported reports). **Six-max reads UTG, HJ, CO, BTN, SB, BB** (through 5.21:
MP, HJ, ...; the first seat acts first, so it is UTG). Eight-max is unchanged. Two, three, four, five and seven seats
are unchanged:

| seats | 5.21 | 5.22 |
|---:|---|---|
| 3 | BTN, SB, BB | unchanged |
| 4 | CO, BTN, SB, BB | unchanged |
| 5 | HJ, CO, BTN, SB, BB | unchanged |
| 6 | MP, HJ, CO, BTN, SB, BB | **UTG**, HJ, CO, BTN, SB, BB |
| 7 | UTG+1, MP, HJ, CO, BTN, SB, BB | unchanged (see FINAL-REPORT-5.22.md, decision 5) |
| 8 | UTG, UTG+1, MP, HJ, CO, BTN, SB, BB | unchanged |

Names are display only: a name stored in a spec, fixture, library or saved study keeps its bytes, and a stored "MP" of
a six-seat table is shown as UTG. A Multiway preflop study names its live seats from the table it was dealt at (six
live seats of an eight-seat table are still MP ... BB). With a straddle, seat 0 (UTG at six-max) posts and the next seat
acts first, as before.
