# EightMax 5.19: what to run on your PC

5.19 changes JavaScript only (the preflop chart model). The Windows programs are rebuilt and carry the new
interface; no trainer or evaluator changed. So the Windows questions of 5.19 are: do the rebuilt programs still pass
everything, and does the Preflop tab show the new charts. **Nothing of 5.11 to 5.19 has run on a physical Windows
PC that I know of**; the open questions of earlier releases are listed at the end.

## 1. The focused run (about 15 minutes)

Double-click **`Run 5.19 focused validation.bat`**.

It runs `mwcli.exe --selftest518` and then `validate_windows519.ps1 -Focused`: the sections of 5.11 to 5.18 and the
new section **"preflop 5.19"**, which checks that `EightMax-Offline.html` and `source\web\lib_deeplib519.js` carry
the chart library of model `pf-5.19-v1` (against the manifest), and that the shipped chart model source is the 5.19
one. The chart model itself runs in the browser, so the script cannot run it; step 3 below does.

Send back: `Windows-focused-validation-5.19.json`, `Windows-focused-validation-5.19.txt`,
`Windows-selftest518-5.19.json`.

## 2. The full run (GPU included; 40 to 140 minutes)

Double-click **`Run 5.19 Windows validation.bat`**.

Send back: `Windows-validation-5.19.json`, `Windows-validation-5.19.txt`, the thirteen
`Windows-selftest*-5.19.json`, `hardware-validation.json`.

## 3. The Preflop tab (two minutes, by hand)

1. Start `EightMax.exe` (or open `EightMax-Offline.html`). Preflop, **15-100bb**, **100bb**.
2. There is a row **Chart** with three buttons; **5.18** is pressed. Under it the note of 5.18 about the estimate.
3. Press **5.19 rules**. The note names model pf-5.19-v1. Press **UTG** under "First in": the raise frequency shown
   is about **15.7%** (5.18: 13.8%). Press **BTN**: about **52.3%** (5.18: 49.9%).
4. Press **5.19 rules + flop solves**. The note says *Experimental* and "the estimate was nearer than these values
   on 10 of 10 pots". **BTN** first in: **51.9%**.
5. Choose **25bb**: the same three buttons; with **5.19 rules**, **UTG** raises **19.4%**.
6. Choose **40bb**: no row "Chart".

Tell me if a number differs or a button is missing. A screenshot of step 4 is enough.

## 4. Optional: more flops on your processor

The solved values failed for lack of flops (CONVERGENCE-5.19.md, sections 2 and 5). Your PC has six times the
threads of the machine that made them. With Node.js 22 installed, in `source\tools`:

    set PF519_FLOPS=48
    set PF519_JOBS=8
    set PF519_MAXIT=2500
    node pf519.js select 100 10 D:\pf100
    node pf519.js round 100 D:\pf100 0
    node pf519.js round 100 D:\pf100 1
    node pf519.js heldout 100 D:\pf100 1

That is 480 flop solves for the round and about 160 for the held-out set, each about three minutes of one thread
and about 1 GB of memory at 100 bb: with 8 at a time, roughly four hours. (With 16 GB of memory do not raise
`PF519_JOBS` above 8.) Send back `D:\pf100\heldout-1.json`, `chart-1.json`, `pots.json`. **I have not run
this on Windows**; the tool uses only Node.js and files, and I see no reason it should not run, but that is not a
test.

## Still open from earlier releases

* 5.17: method `exact-hu` on the graphics card (answered by step 1 or 2).
* 5.13: the `rbes` kit (`rbes-equal-time-results`).
* 5.14: `Run 5.14 equal-time comparison.bat` (`equal-time-results` without `units`).
