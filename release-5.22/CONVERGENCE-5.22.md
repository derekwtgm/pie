# EightMax 5.22: convergence and measurements

Every rule here was written before the measurement it decides (`release-5.22/plan-5.22.json`, committed `0f56603`,
2026-12-02, before any 5.22 code). No percentage of GTO is stated anywhere. "Tested" means the development machine
(Linux, 4 logical processors, shared with other runs) unless a section says otherwise; nothing here ran on your PC.

## 1. Item 1: rbes as the automatic trainer

### 1.1 The basis

Rule P3 of the 5.13 equal-time plan, measured on your PC (i7-13700F, 6 jobs, engine `e9ce3436fa829e47`): rbes better
in the primary family (4 s) on 6 of 6 WIDE games, worse in no interval of either family, never at the table limit
alone; P1 40 of 40. **P3 MET.** 5.22 implements the automatic choice that P3 decides, with the conditions of the 5.22
plan (A1 to A7: native engine, sampled deals with external sampling of the betting, Exact cards, turn or river start,
chip EV or ICM without bounties, satellite field, future hands or cash rules, no option rbes refuses or 5.13 did not
use, a seat with at least 10 hands).

### 1.2 What "validated" covers, and what it does not

* The six WIDE games of 5.13 are turn and river starts with Exact cards and external sampling. **Detailed, Ranked and
  Compact groups were never measured at equal time with rbes**, nor flop or preflop starts with a seat of 10 or more
  hands. Automatic keeps the default trainer there and says why (A3, A4). 5.10 had measured, with Detailed groups,
  36 times the time per deal and 38 times the rows for rbes.
* **Finding while building the M2 test studies:** with the form's default *Automatic* traversal, a native turn or
  river study whose betting tree fits the full-traversal limit trains with **full traversal** (chance-sampled CFR over
  the whole betting tree), where rbes, an external-sampling estimator, does not apply. On the form's Turn and River
  examples this is the case even with all 1,128 hands a seat. Automatic then keeps the default trainer with the reason
  "rbes needs external sampling of the betting; this study uses full traversal". rbes is chosen when the betting is
  sampled: *External sampling* chosen, or a tree larger than the full-traversal limit. Whether rbes should replace full
  traversal was never measured and is not decided here.

### 1.3 M1 (memory on 16 GB) and M2 (table limit): the measurement

Studies: the form's Turn and River examples, two and three players, Exact cards, External sampling, with all hands
(1,081 to 1,128 a seat) and with a mid range (`99+,AJs+,KQs,AQo+`: 69 to 73 hands a seat; the plan named "ranges of at
least 10 hands"; both were run), at the Fast, Balanced and High budgets (48, 112, 224 MiB), 60 s per run, 1 and 4
threads, each trainer: **96 runs**, `mwcli --monitor` (raw rows: `validation/5.22/item1/m1m2-rows.jsonl`).

**M2: holds.** In no run did rbes reach the table limit where the default trainer did not. Both reached it in 8 pairs
(turn, three players or two at 48 MiB, all hands): there rbes stopped after 45 to 770 updates, the default after 45,793
to 800,430. Automatic is not restricted at any budget by M2 (`EM.RBES_AUTO_MIN_BUDGET_MIB = 0`).

**M1: rbes against the default: holds; the 8 GiB projection: fails above 1,536 MiB.** The peak resident memory of rbes
exceeded the default's by at most **2.5 MiB** (limit 300). But the peak of **both** trainers reached up to **5.07
times the strategy budget** (three players, all hands, 112 MiB: 568 MiB), so at the largest budget the form allows,
2,048 MiB, the projected peak with rbes is 2,048 x 5.07 + 256 (key cache) = **10.6 GiB, above the 8 GiB of the rule**.
By the rule, Automatic does not choose rbes above the budget where it fails: the largest budget with a projected peak
under 8 GiB is 1,565 MiB, so **Automatic does not choose rbes above 1,536 MiB** (`EM.RBES_AUTO_MAX_BUDGET_MIB`; an
explicit rbes still trains). The same projection applies to the default trainer, which 5.22 does not change: a
2,048 MiB budget may need about 10 GiB with either trainer. That is a property of 5.21 as well, untested on 16 GB.

Caveat on the "equal time" of these runs: the default trainer, with the 5.10 training streams the form uses, stopped at
its 10,000,000-update bound after about 20 s in most runs; these runs measure memory and the table limit, not quality.

| study | threads | budget MiB | default: stop, updates, peak MiB | rbes: stop, updates, peak MiB | peak rbes - default (MiB) |
|---|---:|---:|---|---|---:|
| river2 all | 1 | 48 | 10M updates, 10,000,000, 15 | 60 s, 164,624, 16 | +1.1 |
| river2 all | 4 | 48 | 10M updates, 10,000,000, 14 | 60 s, 162,775, 15 | +0.6 |
| river2 all | 1 | 112 | 10M updates, 10,000,000, 15 | 60 s, 163,887, 16 | +0.9 |
| river2 all | 4 | 112 | 10M updates, 10,000,000, 14 | 60 s, 158,189, 15 | +1.0 |
| river2 all | 1 | 224 | 10M updates, 10,000,000, 15 | 60 s, 164,820, 16 | +0.5 |
| river2 all | 4 | 224 | 10M updates, 10,000,000, 14 | 60 s, 162,426, 16 | +1.1 |
| river2 mid | 1 | 48 | 10M updates, 10,000,000, 8 | 60 s, 2,818,897, 8 | +0.1 |
| river2 mid | 4 | 48 | 10M updates, 10,000,000, 7 | 60 s, 2,772,380, 7 | +0.1 |
| river2 mid | 1 | 112 | 10M updates, 10,000,000, 8 | 60 s, 2,787,561, 8 | -0.2 |
| river2 mid | 4 | 112 | 10M updates, 10,000,000, 7 | 60 s, 2,732,972, 7 | -0.1 |
| river2 mid | 1 | 224 | 10M updates, 10,000,000, 8 | 60 s, 2,793,654, 7 | -0.2 |
| river2 mid | 4 | 224 | 10M updates, 10,000,000, 7 | 60 s, 2,771,630, 7 | -0.1 |
| river3 all | 1 | 48 | 10M updates, 10,000,000, 51 | 60 s, 101,337, 50 | -1.1 |
| river3 all | 4 | 48 | 10M updates, 10,000,000, 50 | 60 s, 94,332, 50 | -0.6 |
| river3 all | 1 | 112 | 10M updates, 10,000,000, 51 | 60 s, 95,564, 50 | -0.9 |
| river3 all | 4 | 112 | 10M updates, 10,000,000, 50 | 60 s, 95,458, 47 | -3.5 |
| river3 all | 1 | 224 | 10M updates, 10,000,000, 51 | 60 s, 100,069, 50 | -1.2 |
| river3 all | 4 | 224 | 10M updates, 10,000,000, 50 | 60 s, 96,398, 50 | -0.6 |
| river3 mid | 1 | 48 | 10M updates, 10,000,000, 9 | 60 s, 1,773,353, 9 | +0.3 |
| river3 mid | 4 | 48 | 10M updates, 10,000,000, 9 | 60 s, 1,678,865, 9 | -0.1 |
| river3 mid | 1 | 112 | 10M updates, 10,000,000, 10 | 60 s, 1,867,601, 10 | -0.1 |
| river3 mid | 4 | 112 | 10M updates, 10,000,000, 9 | 60 s, 1,710,577, 9 | -0.3 |
| river3 mid | 1 | 224 | 10M updates, 10,000,000, 10 | 60 s, 1,876,908, 9 | -0.3 |
| river3 mid | 4 | 224 | 10M updates, 10,000,000, 9 | 60 s, 1,760,216, 9 | -0.2 |
| turn2 all | 1 | 48 | **table limit**, 98,878, 133 | **table limit**, 72, 100 | -33.6 |
| turn2 all | 4 | 48 | **table limit**, 98,878, 133 | **table limit**, 72, 99 | -33.7 |
| turn2 all | 1 | 112 | 10M updates, 10,000,000, 380 | 60 s, 105,354, 381 | +0.7 |
| turn2 all | 4 | 112 | 10M updates, 10,000,000, 381 | 60 s, 99,089, 381 | +0.7 |
| turn2 all | 1 | 224 | 10M updates, 10,000,000, 380 | 60 s, 100,607, 381 | +0.7 |
| turn2 all | 4 | 224 | 10M updates, 10,000,000, 380 | 60 s, 99,182, 381 | +0.8 |
| turn2 mid | 1 | 48 | 10M updates, 10,000,000, 30 | 60 s, 2,082,986, 33 | +2.3 |
| turn2 mid | 4 | 48 | 10M updates, 10,000,000, 30 | 60 s, 2,059,245, 33 | +2.5 |
| turn2 mid | 1 | 112 | 10M updates, 10,000,000, 30 | 60 s, 2,082,793, 33 | +2.4 |
| turn2 mid | 4 | 112 | 10M updates, 10,000,000, 30 | 60 s, 2,067,211, 33 | +2.3 |
| turn2 mid | 1 | 224 | 10M updates, 10,000,000, 30 | 60 s, 2,103,136, 33 | +2.5 |
| turn2 mid | 4 | 224 | 10M updates, 10,000,000, 30 | 60 s, 2,035,450, 33 | +2.5 |
| turn3 all | 1 | 48 | **table limit**, 45,793, 136 | **table limit**, 45, 103 | -33.0 |
| turn3 all | 4 | 48 | **table limit**, 45,793, 136 | **table limit**, 45, 103 | -33.2 |
| turn3 all | 1 | 112 | **table limit**, 237,132, 566 | **table limit**, 232, 568 | +1.9 |
| turn3 all | 4 | 112 | **table limit**, 237,132, 566 | **table limit**, 232, 568 | +2.0 |
| turn3 all | 1 | 224 | **table limit**, 800,430, 1046 | **table limit**, 770, 1045 | -0.5 |
| turn3 all | 4 | 224 | **table limit**, 800,430, 1045 | **table limit**, 770, 1045 | -0.2 |
| turn3 mid | 1 | 48 | 10M updates, 10,000,000, 151 | 60 s, 1,378,785, 152 | +1.0 |
| turn3 mid | 4 | 48 | 10M updates, 10,000,000, 151 | 60 s, 1,399,720, 151 | +1.0 |
| turn3 mid | 1 | 112 | 60 s, 9,899,671, 151 | 60 s, 1,446,087, 151 | +1.0 |
| turn3 mid | 4 | 112 | 60 s, 8,248,234, 150 | 60 s, 1,387,702, 152 | +1.1 |
| turn3 mid | 1 | 224 | 10M updates, 10,000,000, 150 | 60 s, 1,421,373, 152 | +1.3 |
| turn3 mid | 4 | 224 | 60 s, 9,750,258, 150 | 60 s, 1,390,139, 151 | +1.0 |

### 1.4 Information only: Detailed and Ranked groups with rbes

Planned: rows, deals and memory of rbes against the default trainer, Detailed and Ranked groups, flop3-kings and
flop3-queens-6max, 30 s each, budget 2,048 MiB. **First pair, then stopped:** flop3-kings with Detailed groups: the
default trainer 1,276,773 updates in 30 s, 8.4 million rows, peak **6.5 GiB**; rbes 12,800 updates in 8.9 s, 14.0 million
rows, peak **10.0 GiB**, after which the machine's memory limit killed processes. The rest of this measurement was
stopped so that it would not kill the test suites (section 1.4). This is consistent with 5.10 (38 times the
rows with Detailed groups) and is the reason A3 keeps the default trainer with hand groups. It is information, never
a reason to choose rbes. (A 2,048 MiB budget let both trainers grow far past 2 GiB here: the table budget counts the
strategy rows, not the group-key dictionary.)

## 2. Item 2: does the lead hold at 64 s and 256 s?

### 2.1 The rule (written before any run; `plan-5.22.json`, item 2; the program prints it into `plan.json`)

* Games: the six WIDE games (rg-hu-river, rg-river3, rg-hu-turn, rg-turn3, rg-turn4, rg-icm3-river), spec files of the
  5.13 kit byte for byte; seeds 5131 to 5150 (those of 5.13), paired; one thread; 64-bit streams; table 512 MiB.
* Budgets 64 s and 256 s; units = game x seed x budget, every 64 s unit before any 256 s unit.
* Statistic: per game and budget the mean of ln(NashConv rbes / NashConv default) over seeds, Student-t interval; one
  family of every interval run (12, or 6 for the 64 s family alone), each at 0.05 / (number of intervals).
* **L1 self-check:** 20,000 deals of seed 5131, both trainers, the six games: 12 values equal to the 5.13 Linux build
  bit for bit, otherwise nothing counts. **L2:** 18 of 20 seeds valid per game and budget.
* **HOLDS** at a budget: better on at least 4 of 6 games and worse on none.
* **W, the withdrawal rule:** rbes **worse** on any WIDE game at 64 s or 256 s, or rbes at the table limit where the
  default is not, **withdraws the automatic choice in the next release** (Automatic goes back to the default trainer;
  rbes stays an explicit setting; studies trained with rbes keep their trainer and states). There is no withdrawal
  "for long runs only", because a study's training time is not known when its trainer is chosen.
* Neither HOLDS nor W at 256 s: the choice stays and the lead is reported up to the longest budget at which it HOLDS.

### 2.2 The program and the self-check

`eqtime.exe rbes-long` (part of the shipped `eqtime.exe`, source `tools/eqtime522_long.hpp`). L1 on the development
machine: **12 of 12 identical** (Linux build; and the Windows `eqtime.exe` under Wine 9.0, from a folder with a space
in its name: 12 of 12). The 5.22 engine therefore trains both arms of these games exactly as the 5.13 engine did.
Resume after an interruption and refusal of a folder holding another plan: tested under Wine.

### 2.3 Runtime estimate for your PC

Training 6 x 20 x 2 x (64 + 256) s = 76,800 s; at 6 jobs **12,800 s = 3.6 hours**. Exact NashConv: about 5 s a run for
rg-turn3 and rg-turn4 and under 0.2 s for the others on the development machine: about 3 minutes in all at 6 jobs.
**Full run: about 3.6 hours; the 64 s family alone: about 45 minutes.** The program prints its own estimate before it
starts.

### 2.4 Result

**Not run: this experiment runs on your PC.** The development machine ran only the quick trial (two budgets of 0.5 and
2 s, three seeds; never a result) and the self-check.

## 3. Item 3: no convergence content (display only; no training rule, spec or state changes).
