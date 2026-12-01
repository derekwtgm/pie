# Building EightMax 5.20

Final source/build identifier: `85e8d7f80087729b` (5.19 was `eca9799e980fc6c0`).
**New identifier:** `cash-5.20-v1`: the rake rule, the straddle rule and the cash chart model, under one name.
**New formats**, written only by cash studies: the state magics `EMMC4`, `EMMC1`, `EMMC3`, `EMMCG` (the layout after
the magic is that of `EMMW4`, `EMMW1`, `EMMW3`, `EMMWG`); `"payoffModel":"cash-5.20-v1"` and `"payoffKey"` in state
headers, and `"cashFrom"` in translated states; the JavaScript checkpoint engine `multiway-cash-5.20-v1`; the heads-up
solution file `EM8SOL3`; specs of `"protocol": 5` with `baseProtocol` and `cash`. Plain studies write the formats of
5.19 byte for byte. The identifiers of 5.10 to 5.19 are unchanged.

**Native source files changed in 5.20** (unlike 5.19): the rake is computed in the engine. The toolchain is that of
BUILD-5.19.md; the WebAssembly cores are rebuilt with `tools/build_wasm.sh` (clang 18.1.3), which embeds them in
`web/lib_wasm.js`. The 5.20 tree was built twice in two directories: 9 of 9 artifacts identical in a second build from a fresh copy of the source (validation/5.20/reproducible-build-5.20.txt).

```sh
sh source/tools/build_wasm.sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.19

**Added.** Native (3): `cash520.hpp` (protocol 5, the rake at every terminal, the straddle root, cash magics and
headers, refusals), `cash520_check.hpp`, `mwcli_selftest520.hpp` (`mwcli --selftest520`). Interface (1):
`web/lib_deeplib520.js` (`EM.DEEP_LIB520`). Tools (18): `gen_deep520.js` (cash charts, the library), `pf520.js` (flop
studies, the growth factor, the C5 distances), `c4charts520.sh` (the C4 charts), `c4_520.js` (the C4 statistics and
comparisons), `games520.js`, `cases520.js` (the self-test cases), `c1a520.py`, `c1d520.js`, `hu520_bits.js`,
`gpuemu520.sh`, `js520_identity.js`, `chart520_identity.js`, `continue520.py`, `checkers520_identity.py`,
`oldprograms520.py`, `pf_ui520.js`, `cash_ui520.js`, `validate_windows520.ps1`. Tests: `tests/v520-tables.json` (the
hand-written rule tables, committed before the code) and seven test files, `v520_native`, `v520_js`, `v520_hu`,
`v520_chart`, `v520_py`, `v520_win`, `v520_c4` (`.test.js`); `tests/selftest520/` (cases: specs, refusals, tables,
recorded values). Release: `validation/5.20/windows/cash` (what `--selftest520` reads on Windows), the two launchers.

**Changed.** `VERSION`.
Native (19): `mw.cpp`, `mw.h`, `mw_es.hpp`, `mwcli.cpp`, `action_ev.hpp` (raked reports), `analytics.hpp`,
`mwcli_analytics.hpp`, `study52.hpp`, `explorer.hpp`, `translate518.hpp` (translation between rakes, `cashFrom`),
`checkpoint_native.hpp`, `checkpoint_verify.js`, `ckpt_suite.hpp`, `emz.hpp` (the cash magics), `solver.c`,
`solver.h`, `cfg.c`, `server.c` (the raked heads-up solve, `EM8SOL3`, no GPU with rake), `MW-PROTOCOL.md`.
WebAssembly: `wasm/pf_core.c` (the raked terminals; `web/lib_wasm.js` rebuilt).
Interface (13 besides `lib_wasm.js`): `web/lib_pots.js` (`EM.potLayers` with a rake), `lib_river.js`, `lib_wide.js`,
`lib_checkpoint.js`, `lib_dashboard.js`, `lib_explorer.js`, `lib_select.js`, `lib_study_ui.js`, `lib_river_ui.js`
(the Cash game box), `lib_postflop.js` (the rake in the engine configuration and the raked reports), `worker.js`,
`lib_deep.js` (the option `model: 'cash-5.20-v1'`), `app.js` (the Preflop source Cash 100–250bb, the Postflop rake
fields and the Cash deep preset, the 5.19 `renderDeep` fix). `tools/build.js` (the new library in the page).
Independent checkers: `independent_br48.py` (its own rake); `independent_brhu517.py` (raked postflop specs through
br48's rake; a straddle is refused); `independent_br47.py`, `independent_cfr56.py`, `independent_rbes510.py`,
`independent_response58.py` (refuse a spec with cash).
Tests and their tools: `tests/v59.test.js`, `v510` to `v519` (version lists; the name of the current Windows script;
the unknown-model message in `v519`), `tools/pf_ui519.js` (a check for the fixed bug), `tools/table_ui512.js` (strips
the new source button before comparing with the 5.12 page); `.github/workflows/windows.yml`.

**Not changed:** `native/gpu.c`, `gpu_kernels.cl`, `brhu_kernel.h`, `brhu517.hpp`, `mw_es_impl.hpp`, the CUDA
sources, `eqtime`, the 26 fixtures, the libraries of 5.18 and 5.19 (`lib_charts*.js`, `lib_deeplib.js`,
`lib_deeplib6.js`, `lib_deeplib519.js`), `tools/build_wasm.sh`. The rule for the old paths was: nothing reordered,
new behaviour only in branches that are off when the option is absent. What was checked is the bytes
(VALIDATION-5.20.md, section 2).

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,857,216 | `b173c1c94a33ac5f7b334e0e69f90c326df8807d46df6792f8245179ee67cfdb` |
| `mwcli.exe` | 4,808,192 | `9b9854aa585b9ef5eaba80d810cb9d470f206b4aa6e6442d7ffe5bf736fb1162` |
| `gpustress.exe` | 2,818,560 | `895f743f2f0aa945e04e50dba4ae39718d8da12cb61b74f8539efbbaff5c706f` |
| `eqtime.exe` | 2,905,088 | `d6c2f971927404b5b6cce38007e402184d94c36adfc3fbfcaa0572401f43d130` |
| `EightMax-Offline.html` | 2,552,113 | `a2fb730c491a5b70d5e7166e4fc5b6afc9ee94d3f0bf90c3a4ce9212fb131b01` |
| `validation/5.20/linux-bin/mwcli` | 4,084,456 | `8bd7a3edba92d411f3b45291d0d9e32c1e15ae0f951ec130bfd849ad53326960` |
| `source/web/lib_deeplib520.js` | 200,189 | `901c30a781b2130b581a775e5b537ec2dec796545aec4d8d432c0dd0a7283cce` |


## Packaging

`validation/5.20/release520.py . <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`: the pattern of
`release519.py` (BUILD-5.19.md) with the 5.20 names. It writes `EightMax-Windows-5.20.zip` and the identity file
`EightMax-Windows-5.20.identity.json` beside it, extracts the ZIP into an empty directory and checks the extracted
copy; step 3 also runs `mwcli --selftest520` through the shipped `mwcli.exe` on `validation/5.20/windows/cash` and
checks that the shipped interface carries `EM.DEEP_LIB520` and the model identifier `cash-5.20-v1`. The run on the
delivered build: about 84 MiB.

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax EM_TEST_OLD519=<5.19 source dir> EM_TEST_OLD519_HOST=<5.19 eightmax> EM_TEST_OLD_WEB=<5.19 source dir>/web EM_OLD519_WEB=<5.19 source dir>/web EM_TEST_MWCLI_519=<5.19 mwcli> EM_TEST_CASES520_DIR=validation/5.20/windows/cash node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js
build/linux/mwcli --selftest520 validation/5.20/windows/cash <work dir> all
node source/tools/gen_deep520.js chart --out <chart.json> --seats 6 --depth 200 --rate 0.05 --cap 3 --growth 1
node source/tools/pf520.js flopstudy <chart.json> 'BTN Raise 2.5, BB Call' 16 <out dir> --jobs 2
node source/tools/pf520.js growth <out dir> [--seats N]
node source/tools/pf520.js distances <out dir> <chart.json>
python3 validation/5.20/measure520.py ...           # C2 and C3; validation/5.20/analyze520.py summarizes
bash validation/5.20/run_final520.sh . <5.19 mwcli> <work dir> <5.19 source dir> [git repository of 5.20]
bash validation/5.20/sanitize520.sh . <work dir>
bash validation/5.20/wine520.sh . <wrapper dir> <work dir>
```

Without these variables some of the 5.19 comparisons and case tests of `v520_*` are skipped (with the reason in the
TAP, except four checks of v520_native, below) or fall back: v520_py then compares with SHA-256 values recorded with the 5.19 scripts; v520_js
(`EM_TEST_OLD_WEB`: potLayers, the 5.19 page's refusals, gameHash) and v520_chart (`EM_OLD519_WEB`:
`tools/chart520_identity.js`) skip their 5.19 comparisons unless the 5.19 web directory is at the development
machine's default, `/home/user/old519/source/web`; v520_native reads the 5.19 mwcli from `EM_TEST_MWCLI_519` (default
`/home/user/old519/build/linux/mwcli`), but its 5.19 source directory is fixed at `/home/user/old519/source` with no
variable, so its B0(i) comparison is skipped on any machine without that path; and four of its checks (a plain study
trains to the 5.19 bytes, the 5.19 text of `qualityMetric`, the 5.19 refusals of `EMMC1` and `EMMC3`) are left out
without a message when the 5.19 mwcli is absent. The run delivered here
(`validation/5.20/tests/full-regression.tap.gz`) set neither web variable and ran those comparisons from the
defaults of the development machine. `run_final520.sh` needs the 5.19 tree (its mwcli, host and web directory) for B0 and B1; without the
git repository of 5.20 it skips the check of C1(e) (the commit order of the rule tables) and says so.

Making the C5 measurement again, from `source/tools` of this tree, for S = 100 and 200: `node gen_deep520.js chart
--out <dir>/chart6-S-g1.json --seats 6 --depth S --rate 0.05 --cap 3 --growth 1`, then `node pf520.js flopstudy
<dir>/chart6-S-g1.json 'BTN Raise 2.5, BB Call' 16 <out dir> --jobs 2`; then `node pf520.js growth <out dir>` and
`node pf520.js distances <out dir> <dir>/chart6-S-g1.json`. `validation/5.20/c5/run-charts.sh` and `run-c5.sh` are
the record of the development run and do not run elsewhere: they use fixed paths of the development machine, and
`run-c5.sh` ran the flop studies from a copy of an earlier commit (`4c5defa`, `c5/src-commit.txt`), not shipped. Of
the files the flop study loads, that copy differs from this tree only in `web/lib_postflop.js` (a malformed rake is
now refused; three more internal exports for the tests, `NC0`, `NC1` and `ST`) and `tools/pf520.js` (an option without a value is now
refused); neither is reached by these runs. That copy had no `validation/5.19` beside it, so `c5/distances-100.log`
and `distances-200.log` lack the two lines with 5.19's figures that plan C5(a) asks to print beside; run from this
tree on the shipped flop solves, `distances` prints them (`c5/distances-100-with-5.19.log`, `-200-with-5.19.log`),
and every other line, and `growth`, are the same digit for digit. Making C4 again: `sh source/tools/c4charts520.sh <out dir> none unraked`, then
`sh source/tools/c4charts520.sh <out dir> validation/5.20/c5/growth.json raked`, then
`node source/tools/c4_520.js report <out dir>` (writes `c4-summary.txt` and `c4-summary.json`). The chart model and
the flop solver are deterministic; the files in `validation/5.20/c5` and `c4` should be reproduced digit for digit by
the same Node.js version (v22.23.5 here), apart from the recorded wall-clock times (the "seconds" field of each
chart, flop solve and flop-study file, and the seconds at the end of the progress lines of the logs) and the folder
paths written into `c4-summary.txt`, `c4-summary.json` and the logs; also the order of the lines in
`c4/phase-unraked.log` and `phase-raked.log`, which follows the order in which the two parallel solves start and
finish (the last line of `phase-raked.log`, `raked exit 0`, was written by the development run's wrapper, not by the
script). The library:
`node source/tools/gen_deep520.js library --seats 8,6 --depths 100,150,200,250 --rate 0.05 --cap 3 --growth
validation/5.20/c5/growth.json`.
