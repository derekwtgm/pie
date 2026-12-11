# EightMax 5.34: your chart check, filed and checked

`EightMax-5.34-chart-check-results.zip` is kept here byte for byte (SHA-256
`512115d70f21080924e81c65caced66e297f9cec5dd43d15d154b917f7179e3e`, 6,888,778 bytes, 1,443 files):
* the 1,440 solves;
* `progress.log`, `summary.txt` and `chart-check-report.json`.

Its zip test shows no errors. The decision it feeds is in `../G534-RESULT-5.34.md`.

## The run

* **One run, start to finish.** It began with "0 finished already" and was never restarted.
* **When:** 2026-12-11 from 02:54 to 09:56 UTC by its log: **7.04 hours**.
* **Against the estimate:** about 6.4 hours (5 to 12). The measured estimate after the first 6 solves was 7.3 hours.

| Pot | Hours |
|---|---:|
| 1 BTN Raise 2, BB Call 1 | 0.62 |
| 2 CO Raise 2, BB Call 1 | 0.60 |
| 3 SB Limp, BB Check | 2.13 |
| 4 SB Raise 3, BB Call 2 | 1.24 |
| 5 HJ Raise 2, BB Call 1 | 0.58 |
| 6 SB Limp, BB Raise 3, SB Call 2 | 0.60 |
| 7 UTG Raise 2, SB Call 1.5 | 0.34 |
| 8 UTG Raise 2, BB Call 1 (the retest, 292 solves) | 0.93 |

* **Inside the thread limit:** a limit of 12, so 6 solves at a time, one thread each.
* **Node.js:** v26.13.0, your PC's own, as round 2 used.
* **The kit was checked** by the SHA-256 of its 5 files before the first solve.
* The results zip was rewritten every 30 minutes and after each pot. The one you sent is the last, written when pot 8
  finished.

## Checks

* **Complete:** each of the 8 pot folders holds exactly its results, nothing missing and nothing extra:
  * 164 in each of pots 1 to 7;
  * 292 in pot 8: 64 of set 1, 64 of set 2 and the 164 reference flops.
* **Every result belongs to its job** (pot key and flop cards). `num` and `den` hold 169 finite values for both
  players.
* **The PC's report recomputes byte for byte.** The unchanged `tools/pf534.js report`, run here on a copy of the raw
  files, wrote `chart-check-report.json` and `summary.txt` identical to the ones in your zip.
* **The 48 timing solves:** the first 6 jobs of every pot were also solved on the development machine before delivery.
  * The launcher compared them by digest: identical, 48 of 48.
  * Compared again here field by field (`num`, `den`, iterations, exploitability, engine, hands, key, cards):
    identical, 48 of 48 (`chart-check-check/compare48.json`).
* **Solved again here:** one flop per pot, by a rule fixed before solving: the solve with the largest exploitability
  among those not in the 48 timing solves. **All 8 are identical** to your PC's in `num`, `den`, iterations,
  exploitability, engine and hands (`chart-check-check/resolve.json`). Together with the 48 timing solves, 56 flops
  were solved both on your PC and here, in all 8 pots, and all 56 agree number for number.

  | Pot | Flop | Iterations | % of the pot | Seconds: here / your PC |
  |---|---|---:|---:|---:|
  | 1 BTN Raise 2, BB Call 1 | R-N107-9s8h3d | 60 | 0.499 | 165 / 108 |
  | 2 CO Raise 2, BB Call 1 | R-N158-8s6h2s | 70 | 0.500 | 122 / 77 |
  | 3 SB Limp, BB Check | R-N164-9s3h2d | 150 | 0.528 | 910 / 435 |
  | 4 SB Raise 3, BB Call 2 | R-N094-AsKhTd | 110 | 0.500 | 490 / 320 |
  | 5 HJ Raise 2, BB Call 1 | R-N112-Js7h5s | 60 | 0.496 | 93 / 63 |
  | 6 SB Limp, BB Raise 3, SB Call 2 | R-N138-KhKs9d | 80 | 0.500 | 144 / 91 |
  | 7 UTG Raise 2, SB Call 1.5 | R-N106-Js3h2s | 60 | 0.498 | 55 / 39 |
  | 8 UTG Raise 2, BB Call 1 | R-N053-Ks9h3d | 60 | 0.500 | 138 / 83 |

* **Solve quality:**
  * iterations 40 to 150;
  * engines: 1,418 `wasm-simd-16bit`, 22 `wasm-simd`;
  * **1,439 of 1,440 stopped below 0.5% of the pot.** One reached the solver's cap of 150 iterations at **0.528%**:
    pot 3 (SB Limp, BB Check), reference flop 9s3h2d (`R-N164-9s3h2d`).
  * Two more pot-3 reference solves reached 150 iterations, below 0.5% (0.440% and 0.490%).
  * That cap is the solver's rule since 5.19. The plan sets no rule on it. Round 2 had one such solve, also in pot 3.

## What the PC's summary said, and what decides

The summary printed by the launcher says "retest PASS", with V11 D1 31.24 [16.55, 46.23] and D2 29.01 [13.65, 44.72].
It printed no verdict for G534. G534 needs the round-2 zip, so it is computed only here, as the plan says.

Both verdicts were recomputed here from the raw files of this zip and the round-2 zip, twice:
* with `tools/pf534.js g534`;
* with the separate `validation/5.34/check/g534check.py`.

The two agree on every number to 3.5e-15 relative. The result: **G534 PASSES; the retest PASSES**
(`../G534-RESULT-5.34.md`).

The exit status of the launcher was not sent. Its log ends with COMPLETE, so it should have been 0. That is inferred,
not seen.

## Evidence here (`chart-check-check/`)

* `g534-js.json`, `g534-js.log`: the shipped tool's result and its checks.
* `g534-py.json`, `g534-py.log`: the Python recomputation, with its comparison to the shipped tool.
* `report-recomputed.log`: the PC's report recomputed.
* `compare48.py`, `compare48.json`: the 48 timing solves compared field by field.
* `resolve534.js`, `resolve.json`: the re-solves, with their selection rule.
