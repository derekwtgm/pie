# EightMax 5.23: final report

> **Correction (written after this report, before any run on your PC).** The finding below, "the memory budget
> limits the table, not the program", is **withdrawn**. The peaks of 4.4 to 9.5 GB were those of the measuring tool,
> `mwcli --monitor`, which parses every saved state into a second full copy. With the engine alone, on the path the
> app uses (train, then save the state once), a 1,024 MiB budget peaks at about 0.85 to 1.2 GB, and 2,048 MiB at
> about 2.1 to 2.3 GB. You chose a new build. 5.23 is now a build that measures memory with the engine's own path
> (plan-5.23.json, "5.23 build" and "B amendment 3"). Do not run this kit; the 5.23 build replaces it.

5.23 is a **measurement kit**, not a new build. It runs the unchanged programs of release 5.22 (build
`f238e05a4e03243f`, validated on your PC: 502 passed, 0 failed). Every script checks the SHA-256 and the build id of
`eqtime.exe` and `mwcli.exe` and refuses anything else. No study, fixture, state or checkpoint is touched.

The two measurements that 5.22 left open are decided **on your PC only**. Everything measured here or on a hosted
Windows runner is information: those machines are not your PC and decide nothing.

| file | what |
|---|---|
| `EightMax-5.23-kit.zip` | the kit: extract into the folder that holds your 5.22 `EightMax` folder |
| `WINDOWS-TESTS-5.23.md` | the three steps on your PC and the files to send back |
| `plan-5.23.json` | the rules, written before any measurement, with amendments 1 and 2 (both before any run on your PC) |
| `information/` | development-machine runs and hosted-runner logs (information) |
| `SHA256SUMS-delivery.txt` | checksums |

## A. rbes against the default trainer at 1,024 s (rg-turn4, rg-river3)

These are the two games where the lead of rbes shrank with the budget in 5.22: rg-turn4 0.941 then 0.990, and rg-river3
0.621 then 0.776 (ratio of mean errors, rbes to default). Seeds 5131-5150, six units at a time, about 4 hours. L1 (the
12-value self-check) must pass first, and each game needs 18 of 20 valid seeds; Bonferroni over 2 games.
**Rule W1024:** if rbes is worse on either game (the whole interval above 0), or reaches the table limit where the
default does not, the next release withdraws the automatic choice of rbes. Otherwise the choice stays.

* Tested: the kit's quick form (3 seeds at 2 s) on Linux and on a hosted Windows runner. L1 is 12 of 12 identical on both.
* **Not measured anywhere yet:** the 1,024 s result itself. Only your PC runs it.

## B. Peak memory at 1,024, 1,536 and 2,048 MiB

**Rule:** Automatic may choose rbes up to the largest budget at which (M1a) rbes peaks at most 300 MiB above the default
and (M1b) every peak is at most 8,192 MiB, with every run complete. The outcome sets the cap:

| budget where the rule holds | the cap in the next release |
|---|---|
| 2,048 MiB | the 1,536 MiB cap is removed |
| 1,536 MiB | the cap stays at 1,536 MiB |
| 1,024 MiB | the cap is lowered to 1,024 MiB |
| none | the cap is lowered to 224 MiB |

### Why there are two amendments

Both amendments were written and pushed before any run on your PC. Both are in `plan-5.23.json` with what I had seen
before writing them.

1. **Amendment 1.** The 2-player turn study fits in 62 MiB of table. It was replaced by the Turn example with 3, 4 and
   5 players, and a table that had stopped growing counted as complete.
2. **Amendment 2.** The first full run of B, on this machine and on a hosted Windows runner, showed my plan was still
   wrong. Those trees fit in less than 450 MiB of table, so the three budgets measured the same tree three times.
   * The "cap to 224 MiB" output of that run came from two problems, not from memory use. A run cut off by the time
     limit counted against rbes, and a default run that stopped at its update bound held a smaller table than rbes.
   * The studies are now the Turn and River examples with **eight** players, which reach the table limit at every
     budget. Only a run that ends at the table limit counts as complete.
   * M1a, M1b and the cap rule are unchanged.

### Information: development machine, 4 logical processors, 16 GB (Linux, amendment 2)

| study | budget | default peak | rbes peak | rbes − default |
|---|---|---|---|---|
| turn8-all | 1,024 | 4,673 | 4,438 | −235 |
| river8-all | 1,024 | 4,466 | 4,782 | **+316** |
| turn8-all | 1,536 | 5,041 | 4,709 | −332 |
| river8-all | 1,536 | 4,837 | 5,072 | +235 |
| turn8-all | 2,048 | 9,056 | 8,766 | −290 |
| river8-all | 2,048 | 8,695 (lower bound: time limit) | 9,541 | — |

All values are in MiB. Applied to these numbers, the rule would lower the cap to 224 MiB. Two runs decide that:

* At 1,024 MiB, river8-all with rbes peaked 316 MiB above the default, 16 MiB over the 300 MiB margin. In that pair the
  rbes table held about 3% more rows than the default's.
* At 2,048 MiB, every peak is near 9 GB, and one default run did not fill its table in 600 s.

I keep the rule as written; a third amendment after seeing these numbers would be fitting the rule to the data. Your
PC's run decides.

### Finding: the memory budget limits the table, not the program (both trainers)

* The table stops at 7.9 to 8.9 million rows at 1,024 and 1,536 MiB, and at 16.3 to 16.8 million rows at 2,048 MiB.
  That is why 1,024 and 1,536 MiB peak at nearly the same memory and 2,048 MiB nearly doubles it.
* The program's peak is about 4.4-5.1 GB at 1,024 and 1,536 MiB, and about 8.7-9.5 GB at 2,048 MiB, with **either**
  trainer.
* On a 16 GB PC, a 2,048 MiB study of an eight-player turn or river needs other programs closed.
* This is separate from the cap of rbes. Changing what the budget bounds is engine work for a later release; 5.23 changes
  nothing in the engine.

### Hosted Windows runner (information)

* Kit check, original kit and amendment-2 kit: **PASSED** both times.
* Memory run with amendment 1: the same pattern as this machine, the same rule output, and every peak within about
  100 MiB of this machine's.
* Memory run with amendment 2 (run 46948164523, job 143702026146, log in `information/`):
  * Every run reached the table limit, with the same update counts as this machine; peaks are within 35 MiB of it.
  * The one difference: river8-all with the default trainer at 2,048 MiB filled its table here, peaking at 6,575 MiB.
  * Same rule output, cap to 224 MiB. At 1,024 MiB, river8-all rbes peaked +310 MiB above the default; at 2,048 MiB,
    the largest peak was 9,568 MiB.
  * Information only.

## Proven, tested, untested

* **Proven:** nothing new. The kit runs only the 5.22 programs, whose checks were done in 5.22.
* **Tested:**
  * the kit's quick forms on Linux and on a hosted Windows runner, with L1 12 of 12 identical
  * the statistics, checked against Python
  * the full memory measurement on Linux and on a hosted Windows runner (information)
* **Untested on your PC:** both measurements. They are the only results that decide anything.

## What I decided without asking

* **No new build.** Measuring the shipped 5.22 engine avoids a new `mwcli.exe` (and a new Defender scan) and measures
  exactly what you run. Overrule this if you want 5.23 to be a build.
* **Amendments 1 and 2,** as above.

No percentage of GTO is stated, and cash games and Phase 9 are out of scope.
