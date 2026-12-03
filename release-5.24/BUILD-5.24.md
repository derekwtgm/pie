# Building EightMax 5.24

Final source/build identifier: `78d3759b04b55a3b` (5.23 was `c456acab1e2a9979`). **No new identifier of a format or
training rule.** Every source file outside the changes below is the 5.23 file byte for byte (VALIDATION-5.24.md,
section 2).

The toolchain is that of BUILD-5.23.md and was checked first: the delivered 5.23 archive was extracted into an empty
folder and rebuilt before any change; its fingerprints of BUILD-5.23.md were identical (VALIDATION-5.24.md,
section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.23 (22 files of the fingerprint)

**Interface (1):** `web/lib_wide.js`: `EM.RBES_AUTO_MAX_BUDGET_MIB` is 2,048 (was 1,536), its comment cites 5.23
measurement B, and the reason Automatic gives above the cap names the measurement. Nothing else in the rule changed.
**Native:** none. The engine, `mwcli`, the desktop host, `eqtime` and `gpustress` differ from 5.23 only in their build
identifier.
**Tools (4 new, 1 changed):** new `tools/allow_defender524.ps1` (the Defender allow tool), `tools/windows524_data.js`
(the reference file of the Windows section), `tools/validate_windows524.ps1`, `tools/plan-5.24.json` (the plan, written
before the code); `tools/kit523/common.ps1` accepts a 5.24 build as well as 5.23 (plan amendment 1).
**Tests:** new `tests/v524.test.js` (7 tests); `tests/v522.test.js`: the case "Automatic above 1,536 MiB chooses the
default trainer" becomes "Automatic at 2,048 MiB chooses rbes"; the version lists of `v59` to `v519` (5.24 added); the
workflow checks of `v59` to `v519` and `v520_win` name `validate_windows524.ps1` and `Windows-validation-5.24.json`;
`.github/workflows/windows.yml` runs `validate_windows524.ps1` and adds `v523` and `v524` to its test list.
**Version:** `source/VERSION` is 5.24.
**Launchers:** `launchers/make_script524.py` writes `validate_windows524.ps1`, `Run 5.11 to 5.24 validation.bat` and
`Allow EightMax programs in Defender.bat`.
**Validation (not in the fingerprint):** `validation/5.24/` (the reference file `windows/data524.json`, `b0_524.sh`,
`release524.py`, `powershell/ps_section.sh`, the records of the runs).

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,944,256 | `cc0ba06c1516f344055d45f52981abe6564981e5b42eb7884b3c48839e289946` |
| `mwcli.exe` | 4,819,456 | `47bfda80cc6cd2ff90b249ef828887633dea2f34bfc6166dfc5c77908b0d8c03` |
| `gpustress.exe` | 2,818,560 | `d137235f9af3fb521d339f0decbefda15d6493fc2912e2226f07e99e3331e4a2` |
| `eqtime.exe` | 2,958,848 | `519b0daacddff071f4a5ccd737a28e28f7a84b76b0f1a411cc13c9e0713750e4` |
| `EightMax-Offline.html` | 2,577,774 | `1c03170e43d87f51a8e0a7b88c1af84b5888dcf83db2cddbdbb65a55997f0660` |
| `validation/5.24/linux-bin/mwcli` | 4,097,440 | `9f380d7772e2149505af92ad354c6f175b4dfb9b77c684c6952a77cac5b5d26a` |
| `release-5.24/linux-bin/eightmax` (beside the archive) | 6,046,312 | `c23072d0489a2593a757edb5535917c9a3e936c996a72c635d029df64bcec138` |
| `release-5.24/linux-bin/eqtime` (beside the archive) | 2,185,688 | `3e535e05846518fa7ba0a82a9981ff44fb0539bc5d2f26aef1b71f037fe3213e` |
| `release-5.24/linux-bin/gpustress` (beside the archive) | 2,021,056 | `546ccc71d6da122ca0e2209aa8a35322ff5794b629af2c46c081b778558a3beb` |

The 5.24 tree was built twice, in two directories from two copies of the source: **9 of 9 artifacts identical**
(`validation/5.24/reproducible-build-5.24.txt`).

## Packaging

`python3 validation/5.24/release524.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
(the pattern of `release523.py`; step 3 also trains the Automatic study at 2,048 MiB through the shipped `mwcli.exe`
with 1 and 4 threads to the Linux state, checks the constant in the shipped page, and runs
`allow_defender524.ps1 -CheckOnly` on the extracted copy with PowerShell).

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax EM_TEST_OLD519=<5.19 source dir> EM_TEST_OLD519_HOST=<5.19 eightmax> EM_TEST_OLD_WEB=<5.19 source dir>/web EM_OLD519_WEB=<5.19 source dir>/web EM_TEST_MWCLI_519=<5.19 mwcli> EM_TEST_CASES520_DIR=validation/5.20/windows/cash EM_TEST_OLD521_WEB=<5.21 source dir>/web EM_TEST_OLD523_SRC=<5.23 source dir> node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js
bash validation/5.24/b0_524.sh . <5.23 release root, built> <work dir>        # B0 against 5.23
node source/tools/windows524_data.js . build/linux/mwcli [--check]            # the Windows reference file
python3 launchers/make_script524.py .                                         # the Windows script and the launchers
bash validation/5.24/powershell/ps_section.sh . <work> environment 5.24       # the new section with PowerShell on Linux
```

## A candidate that was not released

Build `2d032b5108d89ea4` had every change above except one line of `allow_defender524.ps1`: it built the path of
`MpCmdRun.exe` from `$env:ProgramFiles` before checking anything, so where that variable is unset (PowerShell outside
Windows) even `-CheckOnly` stopped with an error. The Windows section "5.24" run with PowerShell on Linux found it (its
Defender check failed with exit 1). On Windows the variable is always set, but the tool must not depend on it for a
check: the path is now built only when the variable is set, and `v524` T5 runs `-CheckOnly` without it (it fails on
the old script and passes on the new one). Every step in VALIDATION-5.24.md was run on `78d3759b04b55a3b`.
