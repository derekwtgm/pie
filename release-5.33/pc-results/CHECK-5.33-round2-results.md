# EightMax 5.33 round 2: your results, filed and checked

`EightMax-5.33-round2-results.zip` is kept here byte for byte (SHA-256
`d54f8431f136cef3850ce2af62e6c60eddde76d00648c0703c3fad54fe87ad63`, 4,468,638 bytes, 900 files: 896 solve results, the
report, the values, the summary and the progress log). Filed during 5.34.

**When it was opened.** You asked that it not be opened before `plan-5.34.json` was committed. The plan was committed in
`f73ec6f` at 15:59 UTC. The zip reached this session at about 20:34 UTC and was opened then. Its log shows round 2
finished on your PC at 14:11 UTC, before the commit; nothing of it was known here until it arrived.

Nothing is decided from it in 5.34:

* **G534** needs it together with the chart-check zip of 5.34, which has not arrived.
* **Rule F4 of 5.33** (the chart R2 against R1) needs the chart R2 solved, and no chart is built in 5.34.
* The chart is not shown first.

## The run, from `progress.log` (times in UTC)

* **One run, not interrupted:** 2026-12-10 09:52 to 14:11 (4.33 hours), 896 solves, 0 finished before.
* **Settings:** thread limit 12, so 6 solves at a time, one thread each. Node.js v26.13.0.
* **Kit:** checked against its SHA-256 manifest at the start (`pots.json`, `flopset.json`, `times.json`).
* **Time:** the estimate printed at the start was 4.4 hours. After the first 6 solves it printed 2.9 hours for the
  rest. The run took 4.33 hours.
* **Status at the end:** COMPLETE, all 7 pots finished. The exit status of the launcher was not sent. With COMPLETE it
  should have been 0. That is inferred, not seen.

## The checks, run here

All 16 pass (`round2-check/check.json`, made by `round2-check/check.js` with the unchanged tools of 5.33):

* the round-2 kit of 5.33 matches its manifest;
* each of the 7 pot folders holds exactly its 128 results, none missing and none extra;
* every result belongs to its job (pot key, flop cards);
* `num` and `den` have 169 values for each player, all finite;
* the 6 flops of pot 1 that the development machine solved in the 5.33 quick trial are identical, number for number,
  on your PC (everything but the seconds).

**The report, recomputed.** `tools/pf533r.js report`, unchanged, was run on a copy of the zip's 7 pot folders. It wrote
`round2-report.json`, `round2-values.json` and `summary.txt`, **identical to the zip's, byte for byte**
(`round2-check/recompute-sha256.txt`).

**Solved again here.** Six more flops of your round 2, one in each of pots 2 to 7, were solved again on the
development machine with the unchanged solver (`round2-check/resolve.js`, `round2-check/resolve.json`). They include the
one solve that stopped at the iteration cap and one that used the `wasm-simd` engine. **All 6 are identical, number for
number** (`num`, `den`, iterations, exploitability, engine, hands). With the 6 of pot 1 above, 12 flops in all 7 pots
were solved in both places, and all 12 agree.

| Pot | Flop | Set | Iterations | Exploitability (% pot) | Seconds here | Seconds on your PC | Identical |
|---|---|---|---|---|---|---|---|
| 2 CO Raise 2, BB Call 1 | AhAsKs | set 1 | 60 | 0.4855 | 79 | 55 | yes |
| 3 SB Limp, BB Check | Qs5h3d | set 2 | 150 | 0.6535 | 796 | 512 | yes |
| 4 SB Raise 3, BB Call 2 | AhAsKs | set 1 | 90 | 0.4746 | 239 | 148 | yes |
| 5 HJ Raise 2, BB Call 1 | AhAsKs | set 1 | 80 | 0.3934 | 107 | 67 | yes |
| 6 SB Limp, BB Raise 3, SB Call 2 | AhAsKs | set 1 | 80 | 0.4322 | 122 | 77 | yes |
| 7 UTG Raise 2, SB Call 1.5 | AsKs4s | set 1 | 70 | 0.4671 | 19 | 12 | yes |

The seconds here are slower: the regression suite was running on the same 4 cores.

## Solve quality

* **895 of 896 solves stopped below 0.5% of the pot.**
* **One solve stopped at the iteration cap:** pot 3 (SB Limp, BB Check), set 2, flop Qs5h3d. It reached 150 iterations
  at 0.653% of the pot. This is the flop solver's own rule (tolerance 0.5% of the pot, at most 150 iterations), unchanged
  since 5.19. Stage A used the same rule; none of its solves reached the cap. Plan-5.33 sets no rule on it. The report counts it (`aboveHalfPercent` 1).
* **Engines:** 890 solves used `wasm-simd-16bit` and 6 used `wasm-simd`. The 6 are flops of pot 7 with three cards of
  one suit. The solver picks the engine from the tree.

## What the results are (your report, recomputed)

| Pot | Share of deals at R1 | Solves | Mean seconds | Iterations | Largest exploitability (% pot) | MSE(u1, u2) × 1e4 |
|---|---|---|---|---|---|---|
| BTN Raise 2, BB Call 1 | 7.3% | 128 | 77.4 | 50 to 80 | 0.498 | 6.63 |
| CO Raise 2, BB Call 1 | 6.8% | 128 | 72.5 | 50 to 80 | 0.499 | 6.76 |
| SB Limp, BB Check | 6.6% | 128 | 248.8 | 80 to 150 | 0.653 | 10.58 |
| SB Raise 3, BB Call 2 | 6.5% | 128 | 143.0 | 60 to 120 | 0.4995 | 10.26 |
| HJ Raise 2, BB Call 1 | 6.1% | 128 | 67.7 | 50 to 80 | 0.499 | 6.54 |
| SB Limp, BB Raise 3, SB Call 2 | 3.1% | 128 | 68.8 | 40 to 80 | 0.499 | 6.23 |
| UTG Raise 2, SB Call 1.5 | 1.0% | 128 | 39.3 | 40 to 90 | 0.498 | 4.84 |

MSE(u1, u2) is how far set 1 and set 2 lie apart, as your report gives it. It decides nothing by itself.

**Seconds, against the estimate.** At R1's ranges, the mean seconds a solve are within −10% to +8% of your Stage A seconds
for the same pot at chart E's ranges, which the estimate used. BTN Raise 2, BB Call 1 was not in Stage A; it took 24%
less than its development-machine figure. This bears on the estimate of the 5.34 chart check (CONVERGENCE-5.34.md).

## What it shows

Round 2 ran to its end on your PC, with every result present and well formed. The report recomputes byte for byte, and
every flop solved in both places gives the same numbers. These are the set values that check G534 of 5.34 will use.
