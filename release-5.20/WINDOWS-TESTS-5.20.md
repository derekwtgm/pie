# EightMax 5.20: what to run on your PC

5.20 changes the engine: the rake is computed in the native trainer, the evaluators and the heads-up solver. So the
Windows questions of 5.20 are: do the rebuilt programs still pass everything, do they give on your PC the raked and
straddled states and exact results recorded on Linux, and do the three tabs show the cash options. **Nothing of 5.11
to 5.20 has run on a physical Windows PC that I know of**; the open questions of earlier releases are listed at the
end.

## 1. The focused run (30 to 60 minutes)

Double-click **`Run 5.20 focused validation.bat`**.

It runs `mwcli.exe --selftest520` on its own first, then `validate_windows520.ps1 -Focused`: sections 1, 2, 4, 5 and
20 to 36, that is the 5.10 trainer against its recorded states with every thread count and everything 5.11 to 5.20
added. The new section **"cash 5.20"**:

* the checks of `--selftest520`, imported one by one (the rule tables of the rake and the straddle, the invariant at
  every terminal of the cases, the states and exact / exact-hu bits recorded on Linux, refusals, translation); every
  check the shipped cases define must be in the report;
* `EightMax-Offline.html` and the page `EightMax.exe` serves hold the cash library, and `source\web\lib_deeplib520.js`
  is the file of the manifest;
* a raked river spot solved through `EightMax.exe` (pot 10, stack 10, one pot-sized bet, QQ against AA and KT, rake
  25% without a cap): the call frequency within 0.015 of 0.428571 and the bluff frequency within 0.015 of 0.8, then
  the solution saved as `EM8SOL3` and loaded again with its rake (the text of this check ends with an empty "the
  strategy of the bettor is the same:" - a defect of the text only: the verdict compares every frequency of the
  bettor before and after the load within 0.001, and PASS means they match);
* two raked multiway studies of the cases (six seats on the flop; four seats preflop with a straddle and a capped
  rake) trained with 1, 2, 4 and all logical processors: the states recorded on Linux; and the same studies in frozen
  batches: one state for every thread count and processing mode.

Send back: `Windows-focused-validation-5.20.json`, `Windows-focused-validation-5.20.txt`,
`Windows-selftest520-5.20.json`.

## 2. The full run (GPU included; 60 to 140 minutes)

Double-click **`Run 5.20 Windows validation.bat`**. It runs the fourteen self-tests of `mwcli.exe` (5.7 to 5.18 and
5.20) one by one and then the whole script, the GPU sections included. A raked heads-up solve never uses the GPU
(by design); the GPU sections are those of 5.17 and earlier.

Send back: `Windows-validation-5.20.json`, `Windows-validation-5.20.txt`, the fourteen `Windows-selftest*-5.20.json`
(`Windows-selftest-5.20.json`, `Windows-selftest571-5.20.json`, `Windows-selftest58-5.20.json` to
`Windows-selftest518-5.20.json`, `Windows-selftest520-5.20.json`), and `hardware-validation.json` (written when an
NVIDIA GPU answers).

## 3. The three tabs (five minutes, by hand)

The expected numbers are those of CONVERGENCE-5.20.md, section 5.

1. Start `EightMax.exe` (or open `EightMax-Offline.html`), table switch **8-max**, tab **Preflop**. The sources read
   **Push/fold, 15–100bb, Cash 100–250bb, Custom / ICM**. Press **Cash 100–250bb**.
2. Depth chips **100, 150, 200, 250** and Custom…; **100** is pressed. The note begins "Cash model cash-5.20-v1: no
   ante, rake 5% capped at 3 bb, no flop no drop."
3. Under "First in": **UTG** raises about **10.4%**, **BTN** about **40.4%**; **SB** raises about **38.9%** and limps
   about **19.1%**.
4. Play **BTN** Raise 2.5, **SB** Fold, **BB** Call 1.5. At the flop a note says "The chart takes **0.66** bb of rake
   from this pot (rate × pot × growth, capped)" (5% of the 5.5 bb pot times 2.4).
5. Press **200** (the page stays at the button-against-big-blind flop, now of the 200 bb chart), then under
   "First in" press **BTN**: about **41.7%**; press **SB**: raises about **25.8%**, limps about **33.8%**.
6. Switch to **6-max** and press **100** (the depth chosen in step 5 stays pressed when the table changes): the
   first-in seats are MP, HJ, CO, BTN, SB; **BTN** about **40.4%**, **SB** raises about **38.7%**.
7. Tab **Multiway**, the study form of a new spot: a box **Cash game** ("Cash game rules (rake, straddle)"), not
   ticked. Tick it: the fields for rake % and the cap appear; in a preflop spot the ante becomes none and, with three
   or more seats, a **Straddle** box appears. Ticking it sets the opening size to 5.
8. Tab **Postflop**: the fields **Rake %** and **Cap (bb)** are empty, and the tree presets include **Cash deep**.
   Enter 5 and 1 and solve any board: the accuracy line speaks of the "average gain from deviating (raked game)"
   instead of exploitability.

Tell me if a number differs by more than 0.2 or a control is missing. A screenshot of step 4 is enough.

## 4. Optional: the growth factor on eight seats, on your processor

The rake factor of the cash charts was measured on six seats only (CONVERGENCE-5.20.md, section 6). The same
measurement on eight seats is two charts and 32 flop solves. With Node.js 22 installed, in `source\tools` (the
first line makes the folder, which `gen_deep520.js` does not; if your PC has no D: drive, use another one in every
line and in the files to send back):

    mkdir D:\c5
    node gen_deep520.js chart --out D:\c5\chart8-100.json --seats 8 --depth 100 --rate 0.05 --cap 3 --growth 1
    node gen_deep520.js chart --out D:\c5\chart8-200.json --seats 8 --depth 200 --rate 0.05 --cap 3 --growth 1
    node pf520.js flopstudy D:\c5\chart8-100.json "BTN Raise 2.5, BB Call" 16 D:\c5\out --jobs 6
    node pf520.js flopstudy D:\c5\chart8-200.json "BTN Raise 2.5, BB Call" 16 D:\c5\out --jobs 6
    node pf520.js growth D:\c5\out --seats 8

Each flop solve holds about 1.5 GB; with 16 GB do not raise `--jobs` above 6. Here the six-seat studies took 4.4 and
5.8 processor-hours; on your processor, with six at a time, I would expect two to three hours. Send back
`D:\c5\out\growth.json` and the two `D:\c5\out\flopstudy-8seats-*.json`. **I have not run this on Windows**; the
tools use only Node.js and files.

## Still open from earlier releases

* 5.17: method `exact-hu` on the graphics card (answered by step 1 or 2: both run the section "exact best response
  5.17").
* 5.13: the `rbes` kit (`rbes-equal-time-results`).
* 5.14: `Run 5.14 equal-time comparison.bat` (`equal-time-results` without `units`).
* 5.19: the optional 48-flop round (WINDOWS-TESTS-5.19.md, step 4).
