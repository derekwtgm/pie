# Building EightMax 5.22

Final source/build identifier: `f238e05a4e03243f` (5.21 was `a03b4ec393af1d3a`). **No new identifier of a format or
training rule.** A study without the new trainer setting, and a spec without an estimator key, write the bytes of 5.21
(VALIDATION-5.22.md, section 2). rbes states carry the identifiers they have carried since 5.10 (`rbes-5.10-v1`).

The toolchain is that of BUILD-5.21.md and was checked first: the delivered 5.21 archive was extracted into an empty
folder and rebuilt before any change; the five Windows fingerprints of BUILD-5.21.md and the Linux programs were
identical (VALIDATION-5.22.md, section 1): `g++-mingw-w64-x86-64-posix` 13.2.0-6ubuntu1+26.1, `libz-mingw-w64-dev`
1.3.1+dfsg-1, gcc 13.3.0, clang 18.1.3, Node v22.23.5, Python 3.13.18; Wine 9.0 (started with a minimal environment,
as BUILD-5.5.md notes), PowerShell 7.4.6 and Chromium for tests. The WebAssembly cores are those of 5.21 byte for byte.

```sh
sh source/tools/build_wasm.sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.21

**Interface (8):** `web/lib_pushfold.js` (the one table of position names: `EM.positionNames`, `positionLabel`,
`positionText`), `web/lib_wide.js` (`EM.chooseTrainer`, the trainer of a game, the estimator key of an rbes spec, the
host's rbes identifier, the trainer check on import), `web/lib_river.js` (the trainer of every game; the resolved
setting stored with a 5.22 study), `web/lib_river_ui.js` (the Trainer setting, the trainer line in the form and in
results, live seat names from the dealt table; a new study made in the form starts on Automatic, while the shared example that
the fixture generators use carries no trainer, so every generated fixture keeps its bytes), `web/worker.js` (results name the trainer), `web/lib_dashboard.js`
(seat names from the table; Automatic and rbes trainers; the Trainer tile; the export names the choice),
`web/lib_study_ui.js` (stored six-seat names shown as UTG), `web/app.js` (stored six-max names shown as UTG).
**Native (1):** `native/analytics.hpp` (the same table of names for mwcli's reports). No engine, trainer or format
change; `mwcli` and `EightMax.exe` differ from 5.21 in their build identifier and that table.
**Tools (5 new, 3 changed):** new `eqtime522_long.hpp` (part rbes-long of eqtime, included by `eqtime514.cpp`),
`ui522.js` (Chromium), `windows522_data.js` (the reference files of the Windows section), `validate_windows522.ps1`;
the spec files of seeds 5131-5140 of the six WIDE games and `eqtime-specs/reference513.txt` (from the 5.13 kit, byte for
byte); changed `eqtime514.cpp` (dispatch to rbes-long), `table_ui512.js` and `pf_ui520.js` (the six-seat names).
**Tests:** new `tests/v522.test.js`; `v512.test.js` (six-seat names); `v514.test.js` (the count of spec files in
`eqtime-specs` grows by the 61 files above: 413 to 474; nothing else in that test changed); the version lists of `v59` to `v519` and the
workflow checks of `v520_win` (5.22 added); `.github/workflows/windows.yml` (runs `validate_windows522.ps1` and
`v522.test.js`).
**Launchers:** `launchers/make_script522.py` writes `validate_windows522.ps1`, `Run 5.11 to 5.22 validation.bat` and the
three item-2 launchers.
**Validation (not in the fingerprint):** `validation/5.22/` (the measurements, the reference files, `release522.py`,
`b0_522.sh`, `powershell/ps_section.sh`).

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,944,256 | `5240a484aaa8a14be8d4e1c1248ba0e505213668abbe896efa51059ff5565791` |
| `mwcli.exe` | 4,808,192 | `d3f9f5b0d6d2e6f6060e88be17983bd3cbec481d76a66d77e66b3a5e013f14ed` |
| `gpustress.exe` | 2,818,560 | `f6d237546ee8b86500ca592ab0268ed5ef4280ebdf7e9899ca53c68c383598d4` |
| `eqtime.exe` | 2,958,848 | `7c1f882698f87a7eb059dab98715e7e8080bc707d5e7c4b04fda27a3f635ad69` |
| `EightMax-Offline.html` | 2,577,536 | `6dedb9b897c43100ce1f0289137b696f1462e65ab6307b148670b67bac0167db` |
| `validation/5.22/linux-bin/mwcli` | 4,084,360 | `a0e10807d3db254f12c96ae6c017f6499ca5e8dd2a5f70942ea5a2403e09142a` |
| `release-5.22/linux-bin/eightmax` (beside the archive) | 6,046,312 | `0d676d83a55d54ae0715d7e13f4ebd725bb9ff908b6c10607dffe4cbad703c3c` |
| `release-5.22/linux-bin/eqtime` (beside the archive) | 2,185,688 | `3230d15b25b9ddcde81f0d243993804ffcc0adf4d58243253ceea12701241239` |
| `release-5.22/linux-bin/gpustress` (beside the archive) | 2,021,056 | `0e66c0cfb559ead770fb87ad2816c49675eceb9b3590543b6328fac38d7fee5c` |

The 5.22 tree was built twice, in two directories from two copies of the source: **9 of 9 artifacts identical**
(`validation/5.22/reproducible-build-5.22.txt`).

## Packaging

`python3 validation/5.22/release522.py <staging root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
(the pattern of `release521.py`; step 3 also trains the 5.22 reference study with both trainers through the shipped
`mwcli.exe`, checks the six-seat names of its exported report and runs `eqtime.exe rbes-long --quick`). The staging
root is the release tree with the 5.12 evidence archive extracted into it (the files of
`validation/5.22/evidence-moved.txt` stay outside the release ZIP; the script rebuilds their archive and requires the
SHA-256 delivered with 5.12).

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax EM_TEST_OLD519=<5.19 source dir> EM_TEST_OLD519_HOST=<5.19 eightmax> EM_TEST_OLD_WEB=<5.19 source dir>/web EM_OLD519_WEB=<5.19 source dir>/web EM_TEST_MWCLI_519=<5.19 mwcli> EM_TEST_CASES520_DIR=validation/5.20/windows/cash EM_TEST_OLD521_WEB=<5.21 source dir>/web node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js
bash validation/5.22/b0_522.sh . <5.21 release root, built> <work dir>        # B0 against 5.21
node source/tools/ui522.js EightMax-Offline.html <analytics.json of six-seat.spec.json> <out.json> [screenshots]
node source/tools/windows522_data.js . build/linux/mwcli                       # the Windows reference files
python3 launchers/make_script522.py .                                         # the Windows script and the launchers
bash validation/5.22/powershell/ps_section.sh . <work> environment 5.22       # the new section with PowerShell on Linux
build/linux/eqtime rbes-long --quick                                          # item 2: the quick trial and self-check L1
```

## A first candidate that was not released

Build `b6dfb882e34eb517` put the Automatic setting into the shared example that the form and the fixture generators
both use. Its regression suite caught it: `tools/fixtures52.js --check` found 26 of 26 fixtures different (each gained
`"trainer": "auto"` in its stored spot and game; the stored files themselves were never changed), and B0 (e) failed
the same way. The setting was moved into the form's own new-study path and the build above replaced it; every check
in VALIDATION-5.22.md was run again on `f238e05a4e03243f`. The earlier run is kept as the record
(`validation/5.22/first-candidate/`).
