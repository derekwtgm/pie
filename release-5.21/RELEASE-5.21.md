# EightMax 5.21

Four fixes and no new feature. **Without the fixes' own options every program writes the bytes of 5.20**
(VALIDATION-5.21.md, section 2). No training rule, grouping, evaluator or checkpoint format changed, so no new
identifier was needed: every state, checkpoint and solution of 5.20 loads and continues as before.

What to run on your PC, once: **`Run 5.11 to 5.21 validation.bat`** (WINDOWS-TESTS-5.21.md). Send back
`EightMax-5.21-results.zip`.

## 1. Fix 1: bounty, future-hands and satellite studies trained on the desktop host

Through 5.19 and 5.20, a study with bounties or future hands (payoff model `tour-5.15-v1`) or a large-field satellite
(`satfield-5.13-v1`) trained from the Multiway tab with the desktop host stopped with "Native state belongs to a
different study". The host gives such a study its own identifier, derived from the spec's identifier and the payoff
model (so that older programs refuse its states), and writes the model in the state header; the page compared the
host's state with the identifier before that derivation. The other direction failed too: a study the page had
trained could not be continued on the host.

5.21 changes the page only (`web/lib_wide.js`, `web/worker.js`):

* the page accepts a state with its own identifier (its own saves, as before) or with the host's derived identifier
  for this study's payoff model (`EM.hostStudyId`, the JavaScript copy of the host's derivation);
* when it moves a trained study to the host, it writes the state under the identifier and payoff fields the host
  reports for the study, after checking that they are the derivation of its own (`exportForHost`).

The page's own saves keep their bytes; the host is unchanged. A state of another study, of other bounties, or with
an altered `payoffKey` is still refused. Test: `tests/v521_import.test.js` (fails on 5.20, 7 of 10; passes on 5.21,
10 of 10).

## 2. Fix 2: bounty training on bubble4 (the rule of 5.15 that failed on 4 of 32 pairs)

**Not a defect, by the rule written beforehand; slow convergence, and a faulty rule.** Exact NashConv at 2, 8 and 40
million deals (5 seeds), and with the counter-based philox64 streams to 400 million (3 seeds):

* ko, one future hand, and pko with one future hand converge **at the same rate as the plain game** (NashConv falls 25
  times for 5 times the deals). They start further away, so their ratio to plain is the same at every budget: 5.15's
  "at most 3 times plain" could never be met by them. The rule compared constants, not rates.
* pko (progressive knockout) is slower in L1, because of one seed whose NashConv **rose** sharply near the end of
  training with the old 5.10 random streams (at about update 9.71 million); the same seed with the philox64 streams
  falls evenly. I did not establish why (CONVERGENCE-5.21.md, section 1.4).
* Budgets (extrapolated, not measured) for NashConv below 1e-8 of the prize pool and bounties: about 4e8 to 7e8
  deals with progressive knockout, 5e7 to 1.1e8 with knockout, under 1e7 for the others. **For long bounty trainings use the philox64 streams** (`"trainingStreams":"philox64"`
  in an `mwcli` spec; the Multiway tab still trains with the 5.10 streams).
* Also found: 5.15's table headed "deals" is in updates of 4 deals (CONVERGENCE-5.21.md, section 1.3).

## 3. Fix 3: Compact card grouping

* **The Multiway form warns** whenever "Compact" is the hand grouping: in 5.16's measurement its error was large on 6
  of 8 games and Detailed's on none.
* **The Fast precision preset now uses Detailed** (it used Compact). The default of the form was already Detailed.
  Measured: after the preset's 1,000 updates Detailed's table is at most 4.95 MiB of the preset's 48 on every shipped
  game that used Compact.
* **Unchanged:** the 26 fixtures (the 11 large ones keep Compact, their recorded results unchanged) and your saved
  studies, which open with the grouping they were saved with (the warning shows if it is Compact).
* **The cost** (native trainer, 200,000 deals): Detailed needs 4.6 to 27 times Compact's memory and trains at 0.14 to
  0.59 times its speed (median 0.33). At the fixtures' full budgets (4 to 8 million deals) Detailed fits in 16 GB on
  the flop games (about 3.6 to 6 GiB) but **not on the preflop games** (8 to 10.5 GiB projected): for those, Compact
  stays the only choice that fits, and the warning says so.

## 4. Fix 4: the heads-up solver's cores without rake

* **Cause found.** Regret matching is discontinuous where two actions' values tie exactly: a hand with zero regret
  plays uniformly, but a rounding error of 1e-16 (double) or 1e-7 (float32) of the pot makes it play one action
  purely. After a chance node (the turn or river card) exact ties become rounding noise, and every core rounds
  differently. Counting regrets within that noise as zero brings native and JavaScript from up to 0.74 points apart
  to within 0.002 after 10 iterations, including Jc9c3h, which 5.20 did not trace (CONVERGENCE-5.21.md, section 3.2).
  This was found after the rule-based measurement, which had failed as written on two of four boards.
* **They agree by the better rule** written beforehand: on all four presets, for nine cores (JavaScript, both
  WebAssembly cores, the native solver with 1 and 4 threads on Linux and as the Windows AVX2 build under Wine, and two
  test variants), every pair's interval [-BR1, BR0] contains the game value (A1), each core's own figure is within
  1e-3 points of the double evaluation (A2; largest 1.8e-5), and all are below 0.5 points at 1,000 iterations (A3;
  0.0037 to 0.0117). Different cores give different, equally valid strategies; that is not a defect.
* **New:** the native solver's full-precision check, `/api/check64` (read-only): the stored strategy scored in
  double, beside the float32 figure.
* **Which core to trust** until they agree step by step: the JavaScript core for the exploitability figure (it is
  its own double evaluation); any core's strategy as far as its exploitability says. The native figure was within
  1.8e-5 points of its double check everywhere.

## 5. Small fixes

* The comment at the top of `validate_windows520.ps1` named the 5.10 status and report files; corrected (comment
  lines only; its generator `make_script520.py` writes the corrected text).
* The 5.3 test with a 0.15-second limit could finish its whole study inside the limit on a fast, idle processor and
  then failed. Its budgets are now so large (600 million deals) that no processor finishes them in 0.15 s; 20 of 20
  runs passed.

## 6. What is proven, tested and untested

* **Proven:** A1 (the value of a two-player zero-sum game lies in [-BR1(s), BR0(s)] for every profile s); the
  host's study identifier is a deterministic function of the spec and the model, so the page's copy can be checked
  bit for bit.
* **Tested on the development machine (Linux; Windows programs under Wine; hosted Windows runner):** everything
  above; the regression suite; all self-tests; B0 against 5.20.
* **Untested on your hardware:** all of 5.11 to 5.21 (the last run on your PC was 5.10), your NVIDIA GPU, more than
  4 logical processors, the interface on Windows by hand.
