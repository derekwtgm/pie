# Building EightMax 5.23

Final source/build identifier: `c456acab1e2a9979` (5.22 was `f238e05a4e03243f`). **No new identifier of a format or
training rule.** Every source file outside the changes below is the 5.22 file byte for byte (VALIDATION-5.23.md,
section 2).

The toolchain is that of BUILD-5.22.md and was checked first: the delivered 5.22 archive was extracted into an empty
folder and rebuilt before any change; its nine fingerprints of BUILD-5.22.md were identical (VALIDATION-5.23.md,
section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.22

**Native (1 new, 1 changed):** new `native/mwcli_memory523.hpp` (`mwcli --memory523`); `native/mwcli.cpp` gains two
lines (the include and the dispatch). The engine (`mw.cpp` and everything it includes), the desktop host, `eqtime` and
`gpustress` are unchanged; they differ from 5.22 only in their build identifier.
**Interface:** none (the page differs from 5.22 only in its build identifier).
**Tools (new):** `tools/kit523/` (the scripts of the two measurements, the measurement check, `plan-5.23.json`, the
four specs of measurement B), `tools/windows523_data.js` (the specs and the reference file of the Windows section),
`tools/validate_windows523.ps1`.
**Tests:** new `tests/v523.test.js` (6 tests); the version lists of `v59` to `v519` (5.23 added); the workflow checks
of `v59`, `v511`, `v513` to `v519` and `v520_win` name `validate_windows523.ps1` and `Windows-validation-5.23.json`
instead of the 5.22 names (the same edit 5.22 made for its own script); `.github/workflows/windows.yml` runs
`validate_windows523.ps1`.
**Version:** `source/VERSION` is 5.23.
**Launchers:** `launchers/make_script523.py` writes `validate_windows523.ps1`, `Run 5.11 to 5.23 validation.bat` and the
three measurement launchers.
**Validation (not in the fingerprint):** `validation/5.23/` (the reference file `windows/data523.json`, `b0_523.sh`,
`release523.py`, `powershell/ps_section.sh`, the records of the runs).

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,944,256 | `ecd903044b7f1b905b63fa7cedcd44f0174ec635d531953b40e9616bb3484492` |
| `mwcli.exe` | 4,819,456 | `013b21250b1608bc2ed539de2667ad8fb0fe9fb8a303a73efbd8a3788b575c91` |
| `gpustress.exe` | 2,818,560 | `4d369a77bedcccceb09d42d342282b54c5a7a76911b38628432a0c9c1ac2e3f9` |
| `eqtime.exe` | 2,958,848 | `e0397b5c49e4d998d26790bef86689fc3fd897137d0233ba6c5458e7f13c124a` |
| `EightMax-Offline.html` | 2,577,536 | `58de75dd6e49b59526bb627ce4823baa11b80a5d66bbcc803f0e97623bf60d23` |
| `validation/5.23/linux-bin/mwcli` | 4,097,440 | `1e38de6f939e12da915317fd333e278677439da9fb41a6e129349be2203a9a6b` |
| `release-5.23/linux-bin/eightmax` (beside the archive) | 6,046,312 | `9dcb33c4420915278fcb1e5a9700e2feddfeaab56ae3d5c29945646d4a729f33` |
| `release-5.23/linux-bin/eqtime` (beside the archive) | 2,185,688 | `53f5f71729fbebb81683854802fcdfed73e306e0081fb50f2b5d730e8fbcc236` |
| `release-5.23/linux-bin/gpustress` (beside the archive) | 2,021,056 | `019ea31b80033058148893b09c9fbb4ec61423a1af7076aeda108bee54d3cb41` |

The 5.23 tree was built twice, in two directories from two copies of the source: **9 of 9 artifacts identical**
(`validation/5.23/reproducible-build-5.23.txt`).

## Packaging

`python3 validation/5.23/release523.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
(the pattern of `release522.py`; step 3 also runs `mwcli.exe --memory523` on the four studies of measurement B and
requires the Linux states and the same state from `--monitor`).

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax EM_TEST_OLD519=<5.19 source dir> EM_TEST_OLD519_HOST=<5.19 eightmax> EM_TEST_OLD_WEB=<5.19 source dir>/web EM_OLD519_WEB=<5.19 source dir>/web EM_TEST_MWCLI_519=<5.19 mwcli> EM_TEST_CASES520_DIR=validation/5.20/windows/cash EM_TEST_OLD521_WEB=<5.21 source dir>/web node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js
bash validation/5.23/b0_523.sh . <5.22 release root, built> <work dir>        # B0 against 5.22
node source/tools/windows523_data.js . build/linux/mwcli [--check]            # the specs and the Windows reference file
python3 launchers/make_script523.py .                                         # the Windows script and the launchers
bash validation/5.23/powershell/ps_section.sh . <work> environment 5.23       # the new section with PowerShell on Linux
```

## A candidate that was not released

Build `919eb135b177ca1d` had every change above except the workflow checks of `v59` to `v519`, which still named the
5.22 script; its regression suite failed those 9 tests (and the intermittent heads-up check, VALIDATION-5.23.md,
section 4). The checks were corrected and every step was run again on `c456acab1e2a9979`.
