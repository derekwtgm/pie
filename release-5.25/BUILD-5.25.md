# Building EightMax 5.25

Final source/build identifier: `4479fa8a974291e7` (5.24 was `78d3759b04b55a3b`). **No new identifier of a format or
training rule.** rbes-5.25-uniform (item 2) is a name for a candidate that is **not offered**: no spec, page or program
of 5.25 accepts it as a trainer; `eqtime --unit525u` sets the existing key `"weighting":"uniform"` for the measurement
only. Every source file outside the changes below is the 5.24 file byte for byte (VALIDATION-5.25.md, section 2).

The toolchain is that of BUILD-5.24.md and was checked first: the delivered 5.24 archive was extracted into an empty
folder and rebuilt before any change; its fingerprints of BUILD-5.24.md were identical (VALIDATION-5.25.md,
section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

(Without `CC`, `build.sh` picks `x86_64-w64-mingw32-gcc-posix` on this machine, as above.)

## What changed against 5.24

**Interface (1):** `web/app.js`: the First in row of the preflop chart ends with the big blind, a disabled button with
the title and note "BB wins if everyone folds" (item 5). Nothing else in the page changed.
**Native:** none. The engine, `mwcli`, the desktop host and `gpustress` differ from 5.24 only in their build
identifier.
**Tools:** `tools/eqtime514.cpp` gains two runner modes, `--unit525` (item 3) and `--unit525u` (item 2), from the new
`tools/eqtime525_group.hpp`; every existing mode is unchanged (B0 (h): the 5.22 self-check 12 of 12 identical). New:
`tools/plan-5.25.json` (the plan and its four amendments), `tools/group525.py` and `tools/group525_analyse.py` (the
item 3 runner and analysis on the development machine), `tools/eqg525.cpp`, `tools/rbtrace525.cpp` (item 2 traces),
`tools/pf_ui525.js` (item 5 in Chromium), `tools/kit525/` (`common.ps1`, `group256.ps1`, `uniform.ps1`,
`uniform-reference.json`, 40 specs), `tools/validate_windows525.ps1`. Changed: `tools/kit523/common.ps1` accepts a
5.25 build (amendment 3). `tools/table_ui512.js` (the 5.12 page test) takes the disabled BB button and its note out of
the 8-max views before comparing them with the 5.11 page, as 5.19 and 5.20 did for their rows, and nothing else.
**Tests:** new `tests/v525.test.js` (11 tests); `tests/v520_hu.test.js`: C1(d) checks the agreement rules A1 to A3 of
5.21 (item 1); `tests/v524.test.js`: a comment on amendment 3; the version lists of `v59` to `v519` (5.25 added); the
workflow checks of `v59` to `v519` and `v520_win` name `validate_windows525.ps1` and `Windows-validation-5.25.json`;
`.github/workflows/windows.yml` runs `validate_windows525.ps1` and adds `v525` to its test list.
**Version:** `source/VERSION` is 5.25.
**Launchers:** `launchers/make_script525.py` writes `validate_windows525.ps1` and `Run 5.11 to 5.25 validation.bat`;
`Run 5.25 grouped rbes comparison.bat` and `Run 5.25 rbes uniform check.bat` are new.
**Validation (not in the fingerprint):** `validation/5.25/` (`b0_525.sh`, `release525.py`, the records of items 1 to 4,
the self-tests, the regression record, the reproducible build).

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,944,768 | `af37d3bec625fbc1152f4170277691b1b697a0f874f3cc59d6e9fe2425f8b311` |
| `mwcli.exe` | 4,819,456 | `5f0e9d1aea3d9c7928221f5c0c7e5477d1df4ed33a84bcf36eb2082944e7df15` |
| `gpustress.exe` | 2,818,560 | `eda60bff179bdd081225d441ad61c6e1a2b2287285cba1307482a7350b16465f` |
| `eqtime.exe` | 2,965,504 | `4c0e55d9d9ac183297c10abf732a34806185afe1adba1ed9b24db35186232731` |
| `EightMax-Offline.html` | 2,578,106 | `55024dc628dbba916c3dfd2add08ea8499821bfe0f3965a14418cb21dea868a3` |
| `validation/5.25/linux-bin/mwcli` | 4,097,440 | `f9cca6554d092ce4283bb9de487af92c6e60b23bbebe4e3dfbecb7a3afc2fd98` |
| `release-5.25/linux-bin/eightmax` (beside the archive) | 6,050,408 | `b539a9197ebc4e061df79715f93fe61cf17d877dad6ec91e13aa64383e8cbe52` |
| `release-5.25/linux-bin/eqtime` (beside the archive) | 2,194,200 | `31faa9b85567aae1031b8fd0d87b3da6b575ef5d444edc30f85e616c79713013` |
| `release-5.25/linux-bin/gpustress` (beside the archive) | 2,021,056 | `36f2120547180cc2d9c3e1562585f7783df54ae3683335d795368d40261c2884` |

The 5.25 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.25/reproducible-build-5.25.txt`).

## Packaging

`python3 validation/5.25/release525.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
(the pattern of `release524.py`; step 3 also checks that the shipped page shows BB in the First in row, disabled, and
that `WINDOWS-CI-5.24.md` and `DEFENDER-REPORT-5.25.md` are in the extracted folder). PowerShell is not installed on
this development machine, so the Defender tool's `-CheckOnly` step is recorded as not run in the identity file; the
hosted Windows runner runs it.

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax EM_TEST_OLD519=<5.19 source dir> EM_TEST_OLD519_HOST=<5.19 eightmax> EM_TEST_OLD_WEB=<5.19 source dir>/web EM_OLD519_WEB=<5.19 source dir>/web EM_TEST_MWCLI_519=<5.19 mwcli> EM_TEST_CASES520_DIR=validation/5.20/windows/cash EM_TEST_OLD521_WEB=<5.21 source dir>/web EM_TEST_OLD523_SRC=<5.23 source dir> node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js
bash validation/5.25/b0_525.sh . <5.24 release root, built> <work dir>        # B0 against 5.24
python3 launchers/make_script525.py .                                         # the Windows script and the launchers
python3 source/tools/group525.py build/linux/eqtime source/tools/kit525/specs <out> <cpus> 16,64   # item 3
python3 source/tools/group525_analyse.py <out>/rows.jsonl
```

## A candidate that was not released

Build `f4b181cd8a2a164f` had every change above except the one in `tools/table_ui512.js`. Its regression run found
one failure out of 883 results: the 5.12 Chromium test compares the eight-max chart views with the 5.11 page, and the
new BB button (item 5) is in those views. The change was intended, so the test now takes out exactly that button and
its note, the way it already took out the rows of 5.19 and 5.20. Everything else of that run passed
(`validation/5.25/candidate-f4b181/`). Every step in VALIDATION-5.25.md was run again on `4479fa8a974291e7`.
