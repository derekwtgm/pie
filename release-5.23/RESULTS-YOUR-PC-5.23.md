# EightMax 5.23: results from your PC

## Run 1: `Run 5.11 to 5.23 validation.bat` (2026-12-02, 18 minutes)

`your-pc/EightMax-5.23-results-run1.zip`. Build `c456acab1e2a9979`, physical Windows (Windows 11 Home, i7-13700F with
24 logical processors, 15.8 GiB, RTX 4060 Ti).

**501 passed, 4 failed, 0 skipped, 0 untested.**

**Passed:**
* the GPU: CUDA bit for bit against the CPU, and OpenCL on the RTX 4060 Ti;
* every self-test;
* every section of 5.11 to 5.22 that does not start `eqtime.exe`;
* the 5.23 gates on `--memory523`:
  * it saves the four Linux states;
  * **G1 with 24 threads, 4 of 4 identical** to `--monitor`.

**The 4 failures have one cause: Windows Defender quarantined `eqtime.exe` during the run.**

| check | what happened |
|---|---|
| equal time 5.14, pruning quick trial | every unit "FAILED TO RUN" (eqtime.exe could not start its units) |
| equal time 5.14, threads quick trial | "the file contains a virus or potentially unwanted software" |
| 5.22, self-check L1 | "The system cannot find the file specified" (the file had been removed) |
| 5.23, measurement check | its memory part passed (8 of 8 runs at the table limit); its 1,024 s part needs eqtime.exe |

`eqtime.exe` is built from the 5.22 source; only its build identifier differs. With 5.22 it passed on your PC, and with
5.23 it passed on the hosted Windows runner. The detection is a false positive of the kind that flagged 5.22's
`mwcli.exe`, and nothing in it is evidence about the engine.

Information from the run: at 224 MiB with 24 threads, turn8-all peaks at 218 MiB with the default trainer and 270 MiB
with rbes.

## Run 2: after the Defender exclusions (2026-12-02, 29 minutes)

`your-pc/EightMax-5.23-results-run2.zip`. The same PC and build, with Defender exclusions for `mwcli.exe` and
`eqtime.exe`.

**505 passed, 0 failed, 0 skipped, 0 untested. Every check of 5.11 to 5.23 passed on your PC, the GPU included.**

**The four checks that failed in run 1 now pass:**
* the pruning quick trial: 9 of 9 equal-deals values identical to the Linux build;
* the threads quick trial: 4 of 4 identical;
* the self-check L1: 12 of 12 identical to the 5.13 Linux build;
* the measurement check: exit 0 in 59 s.

**The 5.23 gates:**
* `--memory523` saves the four Linux states;
* G1 with 24 threads, 4 of 4 identical to `--monitor`.

**Still open after run 2:** the two decisions (below).

## Measurement A: rbes against the default trainer at 1,024 s (2026-12-02/03, about 4 hours)

`your-pc/rbes-1024-results/`. eqtime.exe of build `c456acab1e2a9979`, i7-13700F, 6 units at a time. 80 rows, 0
errors.

* **Self-check L1:** 12 of 12 identical to the 5.13 Linux build. **Completeness (L2):** 20 of 20 paired seeds per game.
* **Equal training time:** every run trained for 1,024.000 to 1,024.010 s.
* **Order:** the two arms alternate their order with the seed.
* **Table limit:** none of the 80 runs reached the table limit.

| game | seeds | ratio rbes/default | interval (Bonferroni, 2 games) | verdict | seeds where rbes is lower |
|---|---:|---:|---|---|---:|
| rg-turn4 | 20 | 0.942 | [0.800, 1.109] | unresolved | 13 of 20 |
| rg-river3 | 20 | 0.770 | [0.463, 1.279] | unresolved | 16 of 20 |

**Decision by the rule written before the run (W1024): not triggered.** rbes is worse on neither game, and it never
reached the table limit where the default did not. **The automatic choice of rbes stays.**

* **Independent check:** I recomputed these figures from `raw.jsonl` here (paired ln-ratios, Student t with 19 degrees
  of freedom at 0.0125 per side; t = 2.4334). The ratios and intervals match `summary.json` to 4 decimals. Every
  stored NashConv equals its recorded bits.
* **"Unresolved" is not "better".** At 1,024 s neither interval excludes 1, so rbes is not shown to be better on
  either game.
* **Why rg-river3's interval is wide:** a few seeds where rbes ended far worse. Seed 5145 was 7.2 times worse, and
  seeds 5139 and 5142 were about 4 times worse.
* **Trend of the ratio** (1 s to 1,024 s):
  * rg-turn4: 0.567, 0.667, 0.888, 0.941, 0.990, 0.942.
  * rg-river3: 0.445, 0.480, 0.463, 0.621, 0.776, 0.770.
* **Limits:** two small reference games with exact evaluation. Nothing follows for the other four WIDE games at
  1,024 s, nor for studies with hand groups. No percentage of GTO follows.

**Still open:** measurement B, `Run 5.23 memory measurement.bat`.
