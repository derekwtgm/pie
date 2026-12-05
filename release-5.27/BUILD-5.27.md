# EightMax 5.27: build

Build `d3f1902d4b844639` (`BUILD-INFO.json`), version 5.27. Built on the development machine (Linux, x86-64) with the
toolchain of BUILD-5.26.md. The toolchain was checked first: the delivered 5.26 archive was extracted into an empty
folder and rebuilt before any change; its nine fingerprints of BUILD-5.26.md were identical (VALIDATION-5.27.md,
section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.26

**Native (item 16):** `native/cash520.hpp` and `native/cash520_check.hpp`. A postflop cash study of base protocol 1 or
3 with unequal earlier contributions now carries them in its spec (`potInputs`: the earlier contributions, the seats
that folded and the common pot). The loader rebuilds every terminal's pots from them under the cash rules and refuses
the spec if one differs. A spec of that kind written before 5.27 has no `potInputs`, so it is refused with this reason:
"the earlier contributions are not in the spec (written before 5.27): open the spot in the 5.27 page to rebuild it
(potInputs)". Nothing else in the engine changed. Training is unchanged: with `potInputs`, the same study trains to
the same state bytes as 5.26 (B0 (j)).
**Interface:** `web/lib_wide.js` writes `potInputs` into such a spec. `potInputs` is not part of the studyId, so the
study keeps the identifier 5.26 gave it. `web/lib_deep.js` gains the chart model `cash-5.27-sl-v1`, which is used for
measurement only (item 13 b): a straddled chart in which the small and big blinds may limp. It has its own identifier
and its own trees, and it is refused without a straddle. `cash-5.20-v1` and `pf-5.19-v1` keep their trees and train to
the same bytes (B0 (i)). The chart libraries are unchanged.
**Tools:** new:
* `tools/pf527.js`: items 11, 12, 13 and 14 (growth, straddle, limpcost, cashrefs, cashcheck, cashsolve, cashfit,
  cashcompare, rungs);
* `tools/hu527.js`: item 15;
* `tools/pc527.js`: the PC run;
* `tools/kit527/`: `run.ps1`, `refs.json`, `flops.json`;
* `tools/plan-5.27.json`;
* `tools/validate_windows527.ps1`.

Changed: `tools/kit523/common.ps1` and `tools/kit525/common.ps1` accept a 5.27 build.
**Tests:** new `tests/v527.test.js` (6 tests). The version lists of `v59` to `v519`, `v524` and `v525` add 5.27.
`v520_win` and the workflow checks name `validate_windows527.ps1`. `.github/workflows/windows.yml` runs
`validate_windows527.ps1` and adds `v527` to its test list.
**Version:** `source/VERSION` is 5.27.
**Launchers:** `launchers/make_script527.py` writes `validate_windows527.ps1` and `Run 5.11 to 5.27 validation.bat`.
`Run 5.27 cash checks on this PC.bat` is new.
**Validation (not in the fingerprint):** `validation/5.27/` holds:
* `b0_527.sh` and `release527.py`;
* the measurement folders `c11`, `c12-pipeline`, `c13b`, `c14`, `c15` and `windows/i16`;
* the self-tests, the regression record and the reproducible build.

**An earlier candidate was not released** (build `5e8657078da5bc04`). After its checks, the limped-pot solves of item
11 were found to need about 7 GB each (amendment 4). The PC kit was changed to solve that pot one flop at a time
(`tools/pc527.js`, one argument), with an assertion in `tests/v527.test.js` and amendment 4 in
`tools/plan-5.27.json`. Those three files are the only difference between the two builds. Everything was checked again
on `d3f1902d4b844639` (VALIDATION-5.27.md).

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,949,888 | `a6c2ed34f03d3cf1a535c019c64fed41f33914e75b0fea1a4a4320cf9df2d5d0` |
| `mwcli.exe` | 4,821,504 | `f2d5e3081aca9b376be4c050170e69802e9d529f87dfbfafb8ea012819061a43` |
| `gpustress.exe` | 2,819,584 | `06895930485d208b31f1088902456c259d120baacd7430c3bc31994eb4ab14d8` |
| `eqtime.exe` | 2,967,552 | `8768bdd18cfa377b257018484154dae96c6ca97b8e1f295d8a468e570dfc391e` |
| `EightMax-Offline.html` | 2,581,107 | `dfd1a6509513b3a38260b7d0af1db26445771f5350f90e04b64ae5150e604dc1` |
| `validation/5.27/linux-bin/mwcli` | 4,100,952 | `d1499a8d490ee6ddb79439602ec5a548834044f9aea4b5d1e63ea88ca2ef3683` |
| `release-5.27/linux-bin/eightmax (beside the archive)` | 6,049,824 | `869f039070ac73253efb9ff8fac5b144829375fb034e0449821341a499297fba` |
| `release-5.27/linux-bin/eqtime (beside the archive)` | 2,193,616 | `c611303a44b81f476ad79435e3027d44f85e194716960232065fc722c9fc26bc` |
| `release-5.27/linux-bin/gpustress (beside the archive)` | 2,020,472 | `dacefdbbe73b325c64e95d706361fd4b66fa93028eaac18600fe4ed41bfaeebf` |

The 5.27 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.27/reproducible-build-5.27.txt`).

## Packaging

`python3 validation/5.27/release527.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
follows the pattern of `release526.py`. Step 3 also checks four things:
* `mwcli.exe` refuses the old item 16 spec and trains the new one;
* the shipped page carries `potInputs` and `cash-5.27-sl-v1`;
* the chart libraries keep their bytes;
* the PC kit is complete.

Files that nothing in the archive reads go into `EightMax-5.27-evidence-beside.zip`, beside the archive
(`validation/5.27/beside-the-archive.txt`), to keep the archive below the repository's 100 MB limit.

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax ... node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js   # the environment of BUILD-5.26.md
bash validation/5.27/b0_527.sh . <5.26 release root, built> <work dir>          # B0 against 5.26
python3 launchers/make_script527.py .                                          # the Windows script and the launcher
node source/tools/pf527.js growth <studies dir> <out.json>                     # item 11, rule R11
node source/tools/pf527.js straddle <studies dir> <out.json>                   # item 13 a
node source/tools/pf527.js limpcost <out dir> 6                                # item 13 b (and 8)
node source/tools/pf527.js cashrefs <dir> <chart> [key]; node source/tools/pf527.js cashcheck <dir>          # item 12, rule P0
node source/tools/pf527.js cashsolve <dir> <flops.json> A,B,H 6                # item 12, resumable, at most 6 at a time
node source/tools/pf527.js cashfit <dir> <flops.json> A; node source/tools/pf527.js cashcompare <dir> <flops.json>   # item 12 (and B), rule R12_1
node source/tools/pf527.js rungs <out.json> <calibration.json> <lane dirs...>  # item 14, G14 and R14_1 to R14_3
node source/tools/hu527.js <out.json> --rakes A,B                              # item 15
node source/tools/pc527.js <work dir> build/linux/mwcli [quick]                # the PC run
```
