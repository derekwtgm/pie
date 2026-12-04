# EightMax 5.25

Successor of 5.24 (build `78d3759b04b55a3b`). Repairs and measurements; no change to training. The engine, the
desktop host, mwcli and every format keep their 5.24 source byte for byte (B0, VALIDATION-5.25.md). eqtime gains two
runner modes for the measurements of this release and nothing else. Existing studies, fixtures, states and
checkpoints keep their bytes and their trainer; rbes-5.10-v1 and the Automatic trainer rule are unchanged.
Cash games and Phase 9 are back in scope: Phase 9 is release 5.26, the cash repairs 5.27.

The rules of every comparison were written before it ran (`source/tools/plan-5.25.json`, also
`release-5.25/plan-5.25.json`, with four amendments, each committed before the runs it governs).

## 1. C1(d) is checked by the agreement rules

The 5.20 check compared two rounding-noise figures of the native and JavaScript heads-up cores. It is replaced by the
agreement rules of 5.21 (A1 the intervals intersect, A1r best response at least the policy value with rake, A2 each
core within 1e-3 points of the double-precision evaluation of its own strategy, A3 both below 0.5 points at 1,000
iterations). **20 of 20 runs passed**; the old check failed 7 of 20 on the same unchanged engine.

## 2. The rbes blow-ups on rg-river3: when they happen; no cause stated; a candidate for your PC

* Reproduced bit for bit at your PC's deal counts (9 of 9 runs): the blow-ups are a property of the training, not of
  your PC.
* They are transient excursions of one seat's gain, mostly seat 0, after roughly 60 to 130 million deals, on control
  seeds as well (5146 reaches 10 times its final value at 128M). The 7.2 and 4 times of 5.23 are stops that fell
  inside one. After 32M deals 8 of 54 rbes checkpoints are more than 3 times the lowest earlier value, the default
  trainer 0 of 24.
* The states show the responses to an all-in seat 0 never makes drifting, while linear weighting lets recent deals
  dominate their average; seat 0's best response then exploits them.
* One-change experiments: R2 off (X1) still blows up; uniform weighting (X2) removes every excursion and beats the
  default trainer on all six seeds, but is 1.5 to 2.0 times rbes-5.10-v1 on the three control seeds, so by the
  plan's rule **no cause is stated**.
* The candidate rbes-5.25-uniform is **not offered**. `Run 5.25 rbes uniform check.bat` (about 1.5 hours) decides on
  your PC whether a later release may offer it as an explicit setting. CONVERGENCE-5.25.md, section 2.

## 3. rbes with Compact and Detailed hand groups

rbes refuses representative turn and river groups, so only the two flop games with groups can be compared
(rg-hu-flop, rg-flop3c; Compact and Detailed; 10 seeds; equal time 16 s and 64 s). With **Detailed**, rbes is better
on rg-hu-flop at both budgets (0.67 and 0.80 times the default's NashConv) and on rg-flop3c at 16 s (0.92), and
unresolved on rg-flop3c at 64 s (0.98). With **Compact**, no difference (both trainers sit at the grouping's own
error). By rule G **neither grouping becomes a candidate**: Automatic keeps the default trainer for grouped studies.
rbes is worse nowhere, so neither grouping is closed. CONVERGENCE-5.25.md, section 3.

## 4. Detailed memory, measured by the engine

`mwcli --memory523` on the 5.22 runs: Detailed on flop3-kings peaks at 2,210 MiB with the default trainer and
3,426 MiB with rbes (5.22 reported 6.5 and 10.0 GiB: the measuring tool's copies). No limit relied on those figures;
the 5.22 notes are corrected. Two preflop fixtures with Detailed at full length: 10.2 GiB (btn25-open) and 7.1 GiB
(icm6-bb-call), so 5.21's statement that only Compact fits there is corrected too; the fixtures keep Compact because
fixtures keep their bytes. CONVERGENCE-5.25.md, section 4.

## 5. The preflop chart: BB in the First in row

The First in row now ends with BB, disabled, with the note "BB wins if everyone folds" (clicking it changes nothing).
Tests show BB's range after the small blind raises, at six-max and eight-max, at every depth of the chart library and
in the page in Chromium. Seven-handed position names are unchanged.

## 6. Housekeeping

* `WINDOWS-CI-5.24.md` (the hosted Windows run of the delivered 5.24 archive) is in the release folder.
* `DEFENDER-REPORT-5.25.md`: how to report the Defender false positive on EightMax's programs to Microsoft (not tried
  against Microsoft's page).
* The 5.23 measurement scripts accept 5.25 (amendment 3), so the validation's section "5.23" runs on this build.

## What to run on your PC, in this order

1. `Run 5.11 to 5.25 validation.bat` (75 to 175 minutes; send back `EightMax-5.25-results.zip` and its exit status).
2. `Run 5.25 grouped rbes comparison.bat` (about 2 hours; item 3, information only: by rule G neither grouping is a
   candidate, so its result cannot change Automatic).
3. `Run 5.25 rbes uniform check.bat` (about 1.5 hours; item 2, optional).

Each says which files to send back. The only verdict that waits for your PC is the fix rule of item 2 (step 3).
