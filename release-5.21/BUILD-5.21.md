# Building EightMax 5.21

Final source/build identifier: `a03b4ec393af1d3a` (5.20 was `85e8d7f80087729b`). **No new identifier of a format or
rule:** 5.21 changes no training rule, grouping, evaluator, checkpoint or solution format. Plain and cash studies write
the formats of 5.20 byte for byte (VALIDATION-5.21.md, section 2).

The toolchain is that of BUILD-5.12.md to BUILD-5.20.md, and it was checked first: the delivered 5.20 archive was
extracted into an empty folder and rebuilt before any change, **10 of 10 artifacts identical** to the delivered ones
(the four Windows programs, the four Linux programs, the interface, the WebAssembly cores in `web/lib_wasm.js`):
`g++-mingw-w64-x86-64-posix` 13.2.0-6ubuntu1+26.1, `libz-mingw-w64-dev` 1.3.1+dfsg-1, gcc 13.3.0, clang 18.1.3,
Node v22.23.5, Python 3.13.18; Wine 9.0, PowerShell 7.4.6 and Chromium for tests. The WebAssembly cores of 5.21 are
those of 5.20 byte for byte (`wasm/pf_core.c` is unchanged).

```sh
sh source/tools/build_wasm.sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.20

**Interface (4):** `web/lib_wide.js` (fix 1: `EM.hostStudyId`, the host's derived identifier accepted on import,
`exportForHost`), `web/worker.js` (fix 1: the host import uses `exportForHost`), `web/lib_river_ui.js` (fix 3: the
Compact warning, the Fast preset with Detailed), `web/lib_postflop.js` (fix 4: `check64`, the double evaluation of any
core's stored strategy; two test options, `testStorage64` and `testPerturbW0`, off unless set, never set by the
interface).
**Native (3 + 1 new):** `native/hu_check521.h` (new: the full-precision check), `native/solver.c` (includes it; one
new member of the solver table), `native/solver.h`, `native/server.c` (the route `/api/check64`). Nothing of the
multiway engine (`mw.cpp`, `mwcli`, the evaluators) changed; `mwcli` differs from 5.20 only in its build identifier.
**Tools (7 new):** `hu521.js` (fix 4 measurement), `compact521.js` and `compact_ui521.js` (fix 3), `import521_record.js`
and `windows521_data.js` (the reference files of the Windows section), `validate_windows521.ps1`; and
`validate_windows520.ps1` (its stale header comment corrected; comment lines only).
**Tests:** new `tests/v521.test.js` and `tests/v521_import.test.js`; `tests/v53.test.js` (the 0.15-second test);
version lists of `v59` to `v519` and the workflow checks of `v520_win` (5.21 added, the current script is
`validate_windows521.ps1`); `.github/workflows/windows.yml` (runs `validate_windows521.ps1` and the 5.21 tests).
**Launchers:** `launchers/make_script521.py` writes `validate_windows521.ps1` and the one launcher
`Run 5.11 to 5.21 validation.bat`; `launchers/make_script520.py` writes the corrected 5.20 comment (so that
`validate_windows520.ps1` stays the output of its generator).
**Validation (not in the fingerprint):** `validation/5.21/` (plan.json, the measurements, the reference files of the
Windows section, `release521.py`, `b0_521.sh`, `ladder521.py`, `make_script521.py`, `diagnostics/tie521.sh`).

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,916,608 | `dd967d296b1a485ea418490f0022ad6ddcbd7987272eb45b578b7dfc64b61c52` |
| `mwcli.exe` | 4,808,192 | `213cd0c5a5f4144e8e3519224a0dd4044c7371bd31ddfbb77010f29363fda601` |
| `gpustress.exe` | 2,818,560 | `20c7807abed65562986f0221c15911980bbb460223f1f975cee808adc0053448` |
| `eqtime.exe` | 2,905,088 | `692f87a14c163ce1b7efc6361f882c46e2711233ec94177cbbc73924f97e2503` |
| `EightMax-Offline.html` | 2,560,582 | `87a26e1c5a017733648e818c0ec54b5a4100fa60bd06b086c8f3008b862940f4` |
| `validation/5.21/linux-bin/mwcli` | 4,084,456 | `eb88ad51e35f8e52e3dbf4294e26b689f2406f989a5f8d2e634daf10407682c7` |
| `release-5.21/linux-bin/eightmax` (in the repository, beside the archive) | 6,021,736 | `c52f25e9df8b92dcf47c8e8f247250ac2ec279b7e45306da0ae5a0f2b6292ac4` |

The 5.21 tree was built twice, in two directories from two copies of the source: **9 of 9 artifacts identical**
(the interface, the four Windows and the four Linux programs; `validation/5.21/reproducible-build-5.21.txt`).

## Packaging

`python3 validation/5.21/release521.py . <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`: the
pattern of `release520.py` with the 5.21 names, plus text checks of the shipped interface for fixes 1 and 3. It
writes `EightMax-Windows-5.21.zip` and `EightMax-Windows-5.21.identity.json`, extracts the ZIP into an empty
directory and checks the extracted copy (manifest, build identity, smoke tests of the shipped programs under Wine,
the self-tests 5.7 to 5.20 through the shipped `mwcli.exe`). The 3,896 evidence files of releases 2.3 to 5.8 stay
outside the archive; the script rebuilds their archive and requires the SHA-256 of the one delivered with 5.12.

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax EM_TEST_OLD519=<5.19 source dir> EM_TEST_OLD519_HOST=<5.19 eightmax> EM_TEST_OLD_WEB=<5.19 source dir>/web EM_OLD519_WEB=<5.19 source dir>/web EM_TEST_MWCLI_519=<5.19 mwcli> EM_TEST_CASES520_DIR=validation/5.20/windows/cash node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js
bash validation/5.21/b0_521.sh . <5.20 release root, built> <work dir>        # B0 against 5.20
python3 validation/5.21/ladder521.py L1|L2|report <root> <out dir> [jobs]     # fix 2
node source/tools/compact521.js <mwcli> <out.json>                            # fix 3, the cost
node source/tools/compact_ui521.js <EightMax-Offline.html> <out.json>         # fix 3, the form in Chromium
node source/tools/hu521.js --host <eightmax> [--wine-host <EightMax.exe>] --out <file.json>   # fix 4
bash validation/5.21/diagnostics/tie521.sh . <work dir>                       # fix 4, the cause (after the measurement)
node source/tools/import521_record.js <eightmax> validation/5.21/windows/import521.json   # the Windows reference files
node source/tools/windows521_data.js .
python3 launchers/make_script521.py .                                         # the Windows script and the launcher
```
