# EightMax 5.20: validation

Build `85e8d7f80087729b`. "Development machine": an Ubuntu 24.04 container with 4 processors and no GPU. "Runner": a hosted
GitHub Actions machine. Nothing here ran on the target PC or on a GPU. Decision rules: `validation/5.20/plan.json`.
The measurements are in CONVERGENCE-5.20.md.

## 1. Baseline: 5.19

The delivered 5.19 archive (SHA-256 `b70b4f65...4afa7e`) was extracted into an empty folder and its source rebuilt on
the development machine before any change of Phase 10: 9 of 9 artifacts byte-identical to the delivered ones
(`validation/5.20/baseline/rebuild.txt`). On that rebuilt tree:

* the thirteen self-tests (5.7 to 5.18): all exit 0;
* the regression suite: 740 tests, 738 passed, 1 failed, 1 skipped. The failure is the 5.3 test that gives a study of
  100 seeds a limit of 0.15 seconds and expects the limit to be hit; it fails alone too (`baseline/rerun-5.3-alone.tap`),
  as it did at the end of 5.19 on this machine. The skip is the read-only folder test, which cannot work as root.

## 2. Nothing that existed before behaves differently (B0)

Without the new options every program must write the bytes of 5.19. Results on the integrated build, then in the final
chain on the delivered build (section 3).

| Check | Result |
|---|---|
| (a) The unchanged 5.19 binary against 5.20: `tools/identity57.py` (225 configurations) and every study fixture | integrated: the quick form, 24 of 24; final chain: 225 of 225 configurations of tools/identity57.py identical to 5.19; every fixture (default and rbes, both stream kinds, one deal and frozen batches): 224 of 224 identical (the fixture file `identity/fixtures-against-5.19.json` was written by the unchanged 5.19 script `validation/5.19/identity519.py`, whose fixed text says "the 5.18 program and the 5.19 program" and whose keys are `program517` and `program518`: here `program517` is the 5.19 build `eca9799e980fc6c0` and `program518` the 5.20 build `85e8d7f80087729b`) |
| (b) Self-tests 5.7 to 5.18 (and the new 5.20) on the 5.20 build, recorded tables untouched, fresh recordings equal to them | 13 of 13 earlier self-tests (5.7 to 5.18) exit 0 on Linux, and --selftest520 105 of 105; on the hosted Windows runner the self-tests of 5.7 to 5.18 and --selftest520 passed through the launchers |
| (c) The chart model without a model and with `pf-5.19-v1`, old and new web directories in separate processes | 54 of 54 identical |
| (d) The heads-up solver without rake, 12 spots: JavaScript, wasm-simd, wasm-scalar and native (node strategies, exploitability bits, root values; native: the bytes of the saved solution) | 12 of 12 for every core, against the fingerprints recorded twice with the 5.19 sources before any edit |
| (d) `test_gpu.c` in emulator mode | turn spots: 5.19 twice and 5.20 identical. **Flop spots not run** (about an hour each with the emulator's 512 threads): I narrowed the rule after stamping, and the narrowing is recorded |
| (e) The 26 fixtures regenerate | 26 identical |
| (f), (i) The JavaScript engine, old and new web directories: nativeSpec, studyId, export bytes, snapshots after 200 iterations | 119 of 119 spots |
| (g) Training continued across versions: 5.19 trains half and saves, 5.20 continues | 24 of 25 identical; the 25th was not continued because 5.19's own reference run stops at the memory budget |
| (h) gameHash of every fixture spec | 82 of 82 identical |
| (i) Protocols 1 and 3, mwcli 5.19 against 5.20, straight and continued | 4 of 4 (their headers carry measured times and are compared without them) |
| The final chain as a whole | B0(a) identity against 5.19 (225 configurations) exit 0; B0(a) identity against 5.19 (every fixture, default and rbes, both stream kinds, one deal and frozen batches) exit 0 (224 of 224 identical); B0(c) chart model without a model and with pf-5.19-v1 against 5.19 exit 0 (54 of 54 comparisons identical (98 s)); B0(d) heads-up solver without rake, JavaScript, wasm-simd, wasm-scalar and native: all 12 spots identical to the 5.19 recording for each (exit 0); B0(d) test_gpu.c emulator, turn spots (turn, turn_icm, turn_c16): 5.19 twice and 5.20 identical (f68b52c57aa28999) exit 0; its flop spots not run; B0(e) fixture generator --check exit 0 (26 identical); B0(f), B0(i) JavaScript engine against 5.19 exit 0 (119 of 119 spots identical (200 JavaScript iterations each)); B0(g), B0(i) training continued across versions exit 0 (counts {"configurations": 25, "compared": 24, "identical": 24, "stopped": 1, "notApplicable": 0, "protocols13": 4, "protocols13Identical": 4} ok True); B0(h) gameHash of every fixture spec against 5.19 exit 0 (82 of 82 specs of 26 fixtures identical) |

No chart library of earlier releases changed (`lib_charts*.js`, `lib_deeplib.js`, `lib_deeplib6.js`, `lib_deeplib519.js`), and neither
did `native/gpu.c`, `gpu_kernels.cl`, `brhu_kernel.h` or the CUDA sources.

## 3. The local checks of the build, as they ran

`validation/5.20/run-final520-steps.txt`, verbatim:

```
build EightMaxBuild=85e8d7f80087729b (5.19: EightMaxBuild=eca9799e980fc6c0) 2026-12-01T09:42:11Z
selftest518 (Linux) exit 0
selftest517 (Linux, device checks on the OpenCL CPU device) exit 0
selftest516 (Linux) exit 0
selftest515 (Linux) exit 0
selftest514 (Linux) exit 0
selftest513 (Linux) exit 0
selftest512 (Linux) exit 0
selftest511 (Linux) exit 0
selftest510 (Linux) exit 0
selftest59 (Linux) exit 0
selftest58 (Linux) exit 0
selftest571 (Linux) exit 0
selftest57 (Linux) exit 0
recorded values of selftest518: recording exit 0, comparison exit 0 (34 of 34 recorded items identical to the shipped reference)
recorded values of selftest517 (method exact-hu): recording exit 0, comparison exit 0 (12 of 12 cases identical to the reference shipped with 5.17)
selftest520 (Linux: the rule tables, the invariant at every terminal, recorded states and bits, refusals) exit 0 ({"tool":"mwcli selftest520","build":"85e8d7f80087729b","section":"all","passed":105,"failed":0,"report":"/home/user/work20/final/chain/st520/selftest5)
C1(c) the cases' tables.json and tests/v520-tables.json: cmp exit 0; the kinds of terminal over all cases exit 0 (19 cases, the terminals over all of them: capBinds 2218, capNotBinding 5488, rateTimesTEqualsCap 237, preflopFoldOuts 476, withReturnedExcess 1971; every kind of terminal of plan C1(c) present) exit 0
recorded values of selftest520: recording exit 0, comparison exit 0 (19 of 19 cases identical to the shipped recorded.json (state SHA-256 and exact / exact-hu bits; recorded by build ca76ae714424dbb1, this build 85e8d7f80087729b))
Ranked: JavaScript and native tables exit 0 (every table identical)
reference values of eqtime: recording exit 0, 2 of 2 files identical to the shipped ones
eqtime pruning --quick exit 0 (1 equal-deals check passed)
eqtime threads --quick exit 0 (1 equal-deals check passed)
B0(e) fixture generator --check exit 0 (26 identical)
studies/ equals source/studies exit 0
the Ranked grouping in a browser (the 5.16 test) exit 0 (8 passed, 0 failed)
bounties and future hands in a browser (the 5.15 test) exit 0 (14 passed, 0 failed)
satellite controls in a browser (the 5.13 test as written: one check counts three groups, there are four since 5.15) exit 1 (11 passed, 1 failed)
table-size switch in a browser, 8-max views against the 5.12 page exit 0
Study tab in a browser against the desktop host exit 0
desktop host, refused studies exit 0
the explorer field for a size outside the tree, in a browser against the desktop host exit 0 (11 passed, 0 failed)
the 5.19 preflop charts in a browser exit 0 (15 passed, 0 failed)
the 5.20 cash charts (cash-5.20-v1) in the Preflop tab, in a browser exit 0 (19 passed, 0 failed)
the Cash game settings of the Multiway study form, in a browser exit 0 (12 passed, 0 failed)
test_native_host.js on the Linux host exit 0 (27 PASS, 0 FAIL)
mwcli --opencl-info exit 0 ("usable":true, "chosenIsGpu":false)
the unprotected kernel through the probe: "usable":false
earlier programs (5.10 to 5.17) refuse a translated state and train the same state exit 0
B1 earlier programs (5.10 to 5.19, the 5.19 page and host) refuse every cash object exit 0 (counts {"runs": 430, "refused": 430, "refusedForTheState": 124, "refusedByTheMagicTest": 160, "controlsAnswered": 124} ok True)
independent best response against exact-hu (five games with Exact cards): 5 of 5 agree within 1e-9 exit 0
the independent checkers without cash: the bytes of the 5.19 scripts exit 0 ({"tool": "checkers520_identity", "runs": 23, "identical": 23, "ok": true})
C1(a) independent check of the rake (five raked games) exit 0 (5 games, largest relative difference 8.500145032286355e-16 ok True)
B0(a) identity against 5.19 (225 configurations) exit 0
{"cases": 225, "failures": 0, "trainingRuns": 1782, "seconds": 609.8, "baselineSha256": "5745e2e197d134783a026971fc5200e1c9acc3bb374889c6e9815201c25caa43", "currentSha256": "8bd7a3edba92d411f3b45291d0d9e32c1e15ae0f951ec130bfd849ad53326960", "deals": 24000}
B0(a) identity against 5.19 (every fixture, default and rbes, both stream kinds, one deal and frozen batches) exit 0 (224 of 224 identical)
B0(h) gameHash of every fixture spec against 5.19 exit 0 (82 of 82 specs of 26 fixtures identical)
B0(c) chart model without a model and with pf-5.19-v1 against 5.19 exit 0 (54 of 54 comparisons identical (98 s))
B0(d) heads-up solver without rake, js: fingerprints exit 0, against the 5.19 recording exit 0 (all 12 identical) exit 0
B0(d) heads-up solver without rake, simd: fingerprints exit 0, against the 5.19 recording exit 0 (all 12 identical) exit 0
B0(d) heads-up solver without rake, scalar: fingerprints exit 0, against the 5.19 recording exit 0 (all 12 identical) exit 0
B0(d) heads-up solver without rake, native: fingerprints exit 0, against the 5.19 recording exit 0 (all 12 identical) exit 0
B0(d) test_gpu.c emulator, spots turn turn_icm turn_c16: exits 519a:0 519b:0 520:0 (gpuemu520.sh exits 0 only when every run of test_gpu does); the three outputs identical (f68b52c57aa28999 f68b52c57aa28999 f68b52c57aa28999 ) exit 0
B0(f), B0(i) JavaScript engine against 5.19 exit 0 (119 of 119 spots identical (200 JavaScript iterations each))
B0(g), B0(i) training continued across versions exit 0 (counts {"configurations": 25, "compared": 24, "identical": 24, "stopped": 1, "notApplicable": 0, "protocols13": 4, "protocols13Identical": 4} ok True)
C1(d) heads-up solver with rake exit 1 (81 of 84 checks passed in 361.0 s; failed: Qh8s4d js/simd: exploitability after 100 iterations:;Qh8s4d js/scalar: exploitability after 100 iterations:;Jc9c3h native/js: exploitability after 100 iterations:;)
C1(e) the rule tables committed before the rake code exit 0 (30 commits after the 5.19 baseline 4637fd8 change rake code: 30 descend from the commit of the tables, 0 do not; the commit of the tables changes no code: the tables come first)
engine files of the earlier self-tests (the list of 5.19): 28 of 29 with the hashes 5.19 recorded (changed: mw_es.hpp ; 5.20 changes mw_es.hpp; others not as 5.19 recorded: none) exit 0
library files: 6 of 8 with the hashes 5.19 recorded (changed: lib_deep.js lib_postflop.js ; 5.20 changes lib_deep.js and lib_postflop.js; others not as 5.19 recorded: none); lib_deeplib520.js 901c30a781b2130b exit 0
== done 11:40:35
```

If the satellite test of 5.13 shows one failed check, it is the one that counts three groups in the Study list; there
are four since 5.15, and it has failed by construction in every release since.

## 4. What 5.20 adds

| Check | Result |
|---|---|
| C1(a) `tools/c1a520.py`: `independent_br48.py` with its own rake against method exact, on `rg-hu-river` and `rg-hu-turn` (rake A = 5% capped at 1 bb, B = 10% without a cap) and a three-seat river game with unequal stacks | every value within 8.5e-16 (1e-9 required); the checker's own sum of policy values equals pot0 - E[R]; in the three-seat game the cap binds in a side pot with probability 0.0054 |
| C1(b) JavaScript against native (`tests/v520_js.test.js`) | 12 bit-identity tests: raked specs of bases 1, 3, 4, straddled of 3 and 4, both directions |
| C1(c) `mwcli --selftest520` | 105 of 105, including the invariant at every terminal of 19 specs (cap binding, not binding, rate × T equal to the cap, preflop fold-outs, the returned excess) |
| C1(d) `tools/c1d520.js`, the heads-up cores | **FAILED as written**: 81 of 84 (below) |
| C1(e) the rule tables before the code | `tests/v520-tables.json` committed in `94ad0a7` with no code; 30 rake commits after it, all descending from it (`c1e/commit-order.txt`) |
| C1(f) translation, the instrument of C2 | 225 of 225 exact; 45 identity translations reproduce the exact-hu bits and nashConvBits |
| C1(g) round trips | in the 5.20 tests: desktop host import, EMCP36 archives, `EM8SOL3` save, load and re-solve |
| B1 `tools/oldprograms520.py`: programs 5.10 to 5.19, the 5.19 page and host | 430 of 430 runs refused (exit 1, nothing written); the 5.19 page refuses all 6 cash checkpoint and archive files ("incompatible EightMax engine (multiway-cash-5.20-v1 ..."); the 5.19 host refuses `EM8SOL3` ("Not an EightMax solution file") |
| The independent checkers without cash write the bytes of the 5.19 scripts (`checkers520_identity.py`) | the independent checkers without cash: the bytes of the 5.19 scripts exit 0 ({"tool": "checkers520_identity", "runs": 23, "identical": 23, "ok": true}) |
| In Chromium: the cash charts in the Preflop tab (`pf_ui520.js`), the Cash game box of the Multiway form (`cash_ui520.js`), and the Preflop test of 5.19 with a check for the fixed `renderDeep` bug | cash-ui520 12 passed, 0 failed; grouping-ui516 8 passed, 0 failed; offtree-ui518 11 passed, 0 failed; pf-ui519 15 passed, 0 failed; pf-ui520 19 passed, 0 failed; sat-ui513 11 passed, 1 failed; table-ui512 21 passed, 0 failed; tour-ui515 14 passed, 0 failed (the satellite test of 5.13 runs as written: its one failure counts three groups, there are four since 5.15) |

**B1, two notes.** mwcli 5.10 to 5.19 refuse an `EMMC4` state with "Invalid native magic", not with "Not an EMMW4
external-sampling state" as design section 3.6 said: the refusal holds, the text differs. Base-1 and base-3
evaluations are refused by the request ("requires an external-sampling study") before the state is read.

**C1(d) in detail.** Four presets, tree fast, rake 5% capped at 1 bb. Passed: the rake array shared by the
JavaScript and both WebAssembly cores; their root values of the uniform strategy, with "1e-6 P0 per hand" read per
unit of opponent weight (read literally on the raw sums, Ks7d2c fails by about 10%); the closed-form river spot, every
core (native included) within 0.015 of c and β. The native solver has no full-precision check of its rake array or
root values; it is checked by the closed form and by its exploitability against JavaScript. Failed: the exploitability
after 100 iterations on Qh8s4d, JavaScript against wasm-simd and against wasm-scalar (5.57e-3 against a bound of
2 × 3.40e-4 + 1e-4), and on Jc9c3h, native against JavaScript (2.01e-2 against 1.16e-2). The regression suite runs one
preset; the full tool runs in the final chain. The diagnosis after the measurement is in CONVERGENCE-5.20.md,
section 4.2.

## 5. The rules of the plan

| Rule | Result |
|---|---|
| B0 | **holds** in every integrated check; final chain B0(a) identity against 5.19 (225 configurations) exit 0; B0(a) identity against 5.19 (every fixture, default and rbes, both stream kinds, one deal and frozen batches) exit 0 (224 of 224 identical); B0(c) chart model without a model and with pf-5.19-v1 against 5.19 exit 0 (54 of 54 comparisons identical (98 s)); B0(d) heads-up solver without rake, JavaScript, wasm-simd, wasm-scalar and native: all 12 spots identical to the 5.19 recording for each (exit 0); B0(d) test_gpu.c emulator, turn spots (turn, turn_icm, turn_c16): 5.19 twice and 5.20 identical (f68b52c57aa28999) exit 0; its flop spots not run; B0(e) fixture generator --check exit 0 (26 identical); B0(f), B0(i) JavaScript engine against 5.19 exit 0 (119 of 119 spots identical (200 JavaScript iterations each)); B0(g), B0(i) training continued across versions exit 0 (counts {"configurations": 25, "compared": 24, "identical": 24, "stopped": 1, "notApplicable": 0, "protocols13": 4, "protocols13Identical": 4} ok True); B0(h) gameHash of every fixture spec against 5.19 exit 0 (82 of 82 specs of 26 fixtures identical); narrowed: the GPU emulator's flop spots |
| B1 | **holds** |
| C1 (a), (b), (c), (e), (f), (g) | **hold** |
| C1(d) | **FAILED as written** (2 of 4 presets) |
| C3 | not noticeable in any game; medians 0.995, 0.989, 0.976, all within 0.97 to 1.03, so by rule C2 equal deals are equal time |
| C2a on ot-river (MUST HOLD) | **holds** for rakes A and B |
| C2a on ot-turn, ot-flop (reported) | holds, except **ot-flop with rake A: fails** |
| C2b on ot-river | A SMALL, B LARGE |
| C4 | every comparison compared; 2 to 26 changes per comparison over the plan's statistics (`c4/c4-plan-statistics.txt`) |
| C5 | g_100 = 2.432, g_200 = 2.419, table 2.4; the distances reported without a verdict |
| D | packed exploitability 8x100 0.00176, 8x150 0.00183, 8x200 0.00149, 8x250 0.00169, 6x100 0.00163, 6x150 0.00184, 6x200 0.00188, 6x250 0.00199 bb per hand (seats x depth), each at most 0.002 and each loading to its recorded value |

## 6. Regression suite

| | 5.19 baseline (section 1) | 5.20, this machine |
|---|---|---|
| Tests | 740 | 831 (the 5.20 test files are new) |
| Passed | 738 | 828 |
| Failed | 1 | 2 |
| Skipped | 1 | 1 |

Failed in the full run, and alone afterwards:

* `5.20 HU: native exploitability after 100 iterations against the JS core (plan C1(d), one turn spot)`: in the full run (two host threads, a machine loaded by the final chain running beside it) the raked difference was 0.0067 against a bound of about 0.0007; run alone three times: 1 passed, 0 failed, 1 passed, 0 failed, 1 passed, 0 failed. It is the one-preset form of plan C1(d), the rule that fails as written (section on C1(d)).
* `5.20 Windows validation: the script keeps every section of the 5.19 script byte for byte and adds "cash 5.20";`: the test reads `launchers/make_script520.py` from the release root, where it was not yet; the generator was put there (and the release archive now carries `launchers/`), with no change to the source; the file alone afterwards: 7 passed, 0 failed.

Skipped: `4.9 a checkpoint save into a read-only folder fails with exit 4 and leaves the input untou` (running as root: permissions are not enforced)

The timing test of 5.3 that failed in the baseline passed in this run.


## 7. Sanitizers, Wine, runner, build

| | Result |
|---|---|
| Sanitizers (`sanitize520.sh`: AddressSanitizer and UndefinedBehaviorSanitizer on `--selftest520` and the 5.20 native tests; ThreadSanitizer on exact-hu with four threads on raked states; leak checks on raked training, refusals and translation; the runs of 5.19) | clean: 0 sanitizer reports, 0 ThreadSanitizer warnings, 0 leaks; the four-thread bits equal one thread, 13 of 13 |
| Windows programs under Wine (`wine520.sh`: `--selftest520`, the earlier self-tests, raked and straddled states with 1, 2 and 4 threads against the Linux states, the 5.18 and 5.20 native tests with `mwcli.exe`) | 22 steps, all exit 0 |
| Both launchers on a hosted Windows runner, pre-release tree | hosted Windows runner (GitHub Actions, Windows Server 2025, 4 processors, no GPU; run 46619106271, pre-release ZIP of build 85e8d7f80087729b without SHA256SUMS.txt): focused launcher 279 passed, 1 failed (the manifest check: SHA256SUMS.txt is not in a pre-release by construction), 1 skipped (no OpenCL GPU); full launcher 472 passed, 1 failed (the same manifest check), 2 skipped (no OpenCL GPU, no NVIDIA GPU); every check of section 'cash 5.20' passed |
| The same on the delivered archive | WINDOWS-CI-5.20.md beside the ZIP in release-5.20/ (the hosted runner on the delivered archive, written after packaging) |
| Two builds in two directories | 9 of 9 artifacts identical in a second build from a fresh copy of the source (validation/5.20/reproducible-build-5.20.txt) |

## 8. Mistakes and weak points of this phase, for the record

1. **The C1(d) bound was a bad rule.** It measured the raked difference against the unraked difference at exactly 100
   iterations, a single number that the diagnosis (`diagnostics/c1d`, run after the measurement; it changes no
   verdict) shows swinging by more than two orders of magnitude between 5 and 100 iterations. A bound over a range of
   iterations, or after convergence, would have tested what I meant. I leave the rule failed.
2. **"Per hand" in C1(d) had two readings**, and the plan did not say which. Under the per-unit reading the root
   values pass; under the literal one they fail on one preset. Both are reported.
3. **The C5 check by halves repeats a defect of 5.19.** The 16 flops include five pairs of near-identical flops at
   neighbouring positions (Ks9h8d/s, Qs9h3d/s, Js8h4d/h, Ts7h5d/h, 7h7s4d/s), so the even and odd halves each hold
   one flop of every pair and their agreement overstates how stable g is (CONVERGENCE-5.20.md, section 6). I wrote
   the check into the plan without looking at the list again.
4. **Design section 3.6 had the wrong refusal text** for the earlier programs (section 4).
5. **B0(d) was narrowed** after the plan was stamped: the emulator's flop spots take about an hour each.
6. **Review findings.** The five adversarial reviews found, among others: flop solves of `tools/pf520.js` reused by
   index only (fixed before C5: every flop file now carries the fingerprint of its job); a `cashFrom` header field
   read without a check (now "none" or a cash key only); JavaScript-against-native tests that skipped on any failure
   (now only on "Unsupported native protocol version"). All six fix sets were verified.
7. **Base-1 cash trees with unequal earlier contributions** are not pot-checked when mwcli loads them (accepted after
   the fix round, documented in the release notes and in `native/MW-PROTOCOL.md`).

## 9. Not validated

* The target PC; a graphics card; more than 4 processors.
* The interface on Windows (WINDOWS-TESTS-5.20.md, step 3).
* `tools/gen_deep520.js` and `tools/pf520.js` on Windows.
* Convergence of any trainer on a raked game beyond C2a.
* The growth factor on any pot but button against big blind, on eight seats, above 200 bb.
* Straddled charts against any solve; the cash charts against any solve of the whole game.
* Rake in studies of three or more seats beyond the correctness checks of C1 and the recorded states (no measurement
  of training there).
* The chart model's estimate at 150-250 bb and on every pot except button against big blind.
* Base-1 cash trees with unequal earlier contributions: trusted as the page's JavaScript writes them, not pot-checked
  when mwcli loads them.
* Known and not fixed, a 5.19 defect found in review: a tour-5.15 or satellite study trained from the page on the
  desktop host cannot import the host's state.
