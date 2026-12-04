# EightMax 5.26: build

Build `e9f3f2b92495fd33` (`BUILD-INFO.json`), version 5.26. Built on the development machine (Linux, x86-64) with the
toolchain of BUILD-5.25.md. The toolchain was checked first: the delivered 5.25 archive was extracted into an empty
folder and rebuilt before any change; its nine fingerprints of BUILD-5.25.md were identical (VALIDATION-5.26.md,
section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.25

**Interface (1):** `web/lib_deep.js` gains `estShare3`, a read-only function of the chart model (the estimate's
three-way chance of winning the main pot; item 10). Nothing that trains or shows a chart calls it; the chart model of
5.25 and of 5.26 train to the same bytes (B0 (i)).
**Native:** none. The engine, `mwcli`, the desktop host, `eqtime` and `gpustress` differ from 5.25 only in their build
identifier.
**Tools:** new `tools/pf526.js` (fit-5.26-v1: the flops, charts, reference ranges, rule P0, flop solves, fits, rules
R8_1 and R8_2, and the three-way commands of item 10), `tools/pc526.js` (the PC run), `tools/kit526/` (`run.ps1`,
`flops-check.json`, `benchmark-compare.json`), `tools/plan-5.26.json`, `tools/validate_windows526.ps1`. Changed:
`tools/kit523/common.ps1` and `tools/kit525/common.ps1` accept a 5.26 build.
**Tests:** new `tests/v526.test.js` (6 tests); the version lists of `v59` to `v519` and `v524`, `v525` (5.26 added);
`v525` reads the 5.26 line of `kit525/common.ps1`; `v520_win` names `validate_windows526.ps1`; the workflow checks of `v59`, `v511` and `v513` to `v519` name `validate_windows526.ps1` and `Windows-validation-5.26.json`;
`.github/workflows/windows.yml` runs `validate_windows526.ps1` and adds `v526` to its test list.
**Version:** `source/VERSION` is 5.26.
**Launchers:** `launchers/make_script526.py` writes `validate_windows526.ps1` and `Run 5.11 to 5.26 validation.bat`;
`Run 5.26 preflop fit on this PC.bat` is new.
**Validation (not in the fingerprint):** `validation/5.26/` (`b0_526.sh`, `release526.py`, `benchmark/`,
`three-pipeline/`, `three-memory/`, the self-tests, the regression record, the reproducible build).

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,946,816 | `53357fa32303230fbff8d41323aeab17bb3a07b407be1fd570848188724edba3` |
| `mwcli.exe` | 4,819,456 | `8d2613eaa9bdd8bf9ea579045c5664907ea7f5048b1fdfa15ffc086c1e6c957a` |
| `gpustress.exe` | 2,818,560 | `5a7b248916ca99104d1b4b7224ddfe926e8bc43c4bc2996db2ab777a2f9ea191` |
| `eqtime.exe` | 2,965,504 | `919be46817cf59ddd1f333a71eb95d434cc5e3fd96df555c05970513d55e3c64` |
| `EightMax-Offline.html` | 2,579,889 | `cdd8fa4f9fce496b546ad9518768111034ba42b5b64f589705a01bc9627e6abe` |
| `validation/5.26/linux-bin/mwcli` | 4,097,440 | `02ef2e75bdfbb2c43bf7f047779bab8778d166e3a7e7f3485c4c3e10f68d2b25` |
| `release-5.26/linux-bin/eightmax (beside the archive)` | 6,050,408 | `10653c3c571457b8411946f616af84360d942e512aa000f6b3546e9fb3c3a0e3` |
| `release-5.26/linux-bin/eqtime (beside the archive)` | 2,194,200 | `18eef4759788bd6862e33b8204bd4c76dd25bf01e2af967930db325b7b375097` |
| `release-5.26/linux-bin/gpustress (beside the archive)` | 2,021,056 | `dba979293658120e6ca4370544662537ed264bd4b5115b4ebfc192c26ed17e06` |

The 5.26 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.26/reproducible-build-5.26.txt`).

## Packaging

`python3 validation/5.26/release526.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
(the pattern of `release525.py`; step 3 also checks that the shipped page carries `estShare3`, that the four chart
libraries keep their 5.25 bytes and that the PC kit is complete). Nine files that nothing in the archive reads go into
`EightMax-5.26-evidence-beside.zip`, beside the archive (`validation/5.26/beside-the-archive.txt`), to keep the
archive below the 100 MB limit of the repository.

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax EM_TEST_OLD519=<5.19 source dir> EM_TEST_OLD519_HOST=<5.19 eightmax> EM_TEST_OLD_WEB=<5.19 source dir>/web EM_OLD519_WEB=<5.19 source dir>/web EM_TEST_MWCLI_519=<5.19 mwcli> EM_TEST_CASES520_DIR=validation/5.20/windows/cash EM_TEST_OLD521_WEB=<5.21 source dir>/web EM_TEST_OLD523_SRC=<5.23 source dir> node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js
bash validation/5.26/b0_526.sh . <5.25 release root, built> <work dir>        # B0 against 5.25
python3 launchers/make_script526.py .                                         # the Windows script and the launcher
node source/tools/pf526.js draw <dir>/flops.json                              # item 7: the 164 flops
node source/tools/pf526.js chart <dir> 6 25 E                                 # item 8: chart E (PF526_TOL 0.0005)
node source/tools/pf526.js refs <dir> E '3:Raise 2|5:Call 1'
node source/tools/pf526.js check <dir>                                        # rule P0
PF526_JOBS=3 node source/tools/pf526.js solve <dir> <dir>/flops.json A,B,H     # 164 flop solves, resumable
node source/tools/pf526.js fit <dir> <dir>/flops.json A '3:Raise 2|5:Call 1'   # and B
node source/tools/pf526.js compare <dir> <dir>/flops.json '3:Raise 2|5:Call 1' # rule R8_1
node source/tools/pf526.js tables <dir> A '3:Raise 2|5:Call 1' <dir>/tables-A.json; node source/tools/pf526.js chart <dir> 6 25 A <dir>/tables-A.json   # and B
node source/tools/pf526.js ranges <dir> 6                                     # rule R8_2
node source/tools/pc526.js <work dir> build/linux/mwcli [quick]               # item 10 (the PC run)
```
