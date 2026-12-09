# EightMax 5.32 Stage A: your results, filed and checked (rule F6)

`EightMax-5.32-stageA-results.zip` is kept here byte for byte (SHA-256
`17d6ff9ff5baf535be22a6455acba61683b1890635bd62abce2879d9b29055a4`, 10,024,584 bytes, 2,052 files: 2,044 solve results, the
report, the values, the summary and the progress log). Filed during 5.33.

## The run, from `progress.log`

* **One run, not interrupted:** 2026-12-09 02:46 to 12:13 local time (9.45 hours), 2,044 solves.
* **Settings:** thread limit 12, so 6 solves at a time, one thread each. Node.js v26.13.0.
* **Kit:** checked against its SHA-256 manifest at the start.
* **Speed:** your first 6 solves took 0.87 times as long as on the development machine. The estimate printed at the
  start was 7.8 hours.
* **Solve quality:** every solve stopped below 0.5% of the pot (largest 0.49996%). None reached the iteration cap.
* **Development-machine comparison:** the 42 solves also made on the development machine are identical, number for
  number. This is reported, not deciding.

## F6 (a): recomputed here from the raw num and den of every solve

`tools/pf532a.js report`, unchanged, was run on a copy of the zip's 7 pot folders. It wrote:
* `stageA-report.json`;
* `stageA-values.json`;
* `summary.txt`.

All three are **identical to the zip's, byte for byte** (`stageA-check/recompute-sha256.txt`). Every F1 number and verdict
is the same.

A second recomputation, written apart from that code (`stageA-check/f6check.py`: Python and numpy, with its own
aggregation, error and bootstrap code), gives:
* the same 7 verdicts;
* every number to within 2.0e-14 (relative).

## F6 (b): the launcher's checks, run again here

All 35 checks pass (`stageA-check/f6check.json`):
* the kit files of 5.32 match their manifest;
* each pot folder holds exactly its 292 results;
* every result belongs to its job (pot key, flop cards);
* num and den have 169 values for each player, all finite;
* every pot the report counts has all 292 results.

## What the results say (as your report, recomputed)

| Pot | Share of deals | MSE × 1e4: estimate / set 1 / set 2 | V11 D1 [95%] | V11 D2 [95%] | A11 | F1 |
|---|---|---|---|---|---|---|
| SB Limp, BB Check | 9.9% | 63.39 / 14.07 / 15.47 | 49.31 [25.00, 71.22] | 47.92 [21.05, 70.66] | pass | PASS |
| CO Raise 2, BB Call 1 | 4.9% | 27.02 / 10.87 / 10.93 | 16.15 [1.75, 30.71] | 16.09 [0.91, 31.41] | pass | PASS |
| HJ Raise 2, BB Call 1 | 4.6% | 27.35 / 10.14 / 10.49 | 17.20 [2.97, 31.29] | 16.86 [1.16, 32.03] | pass | PASS |
| UTG Raise 2, BB Call 1 | 3.9% | 27.14 / 11.12 / 10.79 | 16.02 [1.29, 30.81] | 16.35 [**−0.50**, 32.43] | pass | **FAIL** |
| SB Limp, BB Raise 3, SB Call 2 | 1.8% | 90.12 / 8.00 / 8.78 | 82.12 [57.26, 105.66] | 81.34 [51.45, 107.86] | pass | PASS |
| SB Raise 3, BB Call 2 | 1.0% | 79.17 / 13.67 / 12.50 | 65.50 [45.55, 84.40] | 66.67 [45.24, 87.79] | pass | PASS |
| UTG Raise 2, SB Call 1.5 | 0.7% | 150.35 / 11.28 / 11.37 | 139.07 [86.96, 190.78] | 138.97 [85.99, 192.97] | pass | PASS |

* **6 of 7 pots pass F1.** At most 0.175 would be expected to pass by chance.
* **Stop rule: GO ON.** It needed three or more passing pots.
* **UTG Raise 2, BB Call 1 fails F1** by a small margin: set 2's lower bound is −0.50 × 1e-4, just below zero. That pot
  keeps the 5.18 estimate.
