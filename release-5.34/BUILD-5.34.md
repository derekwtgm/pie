# EightMax 5.34: build

Build `93c7fae24fb09741` (`BUILD-INFO.json`), version 5.34. It was built on the development machine (Linux, x86-64) with the
toolchain of BUILD-5.30.md.

**This is the third build of 5.34.** Two earlier builds each failed one regression test, both because 5.34 changed a
file that an old test reads and I did not change the test with it:

* `c8109630c7a06393`: nine old tests (`v59`, `v511`, `v513` to `v519`) still named `validate_windows533.ps1` and
  `Windows-validation-5.33.json` in the release tree's `windows.yml`, which 5.34 points at `validate_windows534.ps1`
  (test 535 failed; the run was stopped there).
* `36fef26dbc98d58b`: `v525` still expected the version line of `tools/kit525/common.ps1` to end at 5.33 (test 765
  failed; 1,004 tests, 1,000 passed, 1 failed, 3 skipped).

The ten tests were corrected. The tests are in the fingerprint, so the build identifier changed each time; the program
code did not. Everything was run again on this build (VALIDATION-5.34.md, section 0). Neither earlier build was packaged
or delivered.

**The toolchain was checked first.** The delivered 5.33 archive and the archive delivered beside it were extracted into
an empty folder. It was rebuilt before any change and gave build `c120f595c7f7c533` again: 5 of 5 artifacts byte for
byte. Its regression suite and self-tests were run (VALIDATION-5.34.md, section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.33

**Native:** nothing. The engine, the hosts, mwcli, gpustress and eqtime are compiled from the 5.33 source; only the
build identifier embedded in them differs.

**Interface:** nothing. Every file of `source/web` is the 5.33 file byte for byte; no library is added. The built page
differs from the 5.33 page only by the version and the build identifier that `tools/build.js` writes into it. B0 (p)
swaps them back and finds the 5.33 page byte for byte.

**Tools.** New:

* `tools/pf534.js`: the fresh reference flops (`draw`), the kit (`kit`), the timing solves (`devtimes`), the report on
  the PC (`report`), and G534 with the retest (`g534`);
* `tools/pc534c.js` and `tools/kit534c/`: the runner and the kit of the chart check. The kit holds:
  * the 8 pot records;
  * refset-5.34-v1;
  * flopset-5.32-v1;
  * your PC's Stage A seconds (`times.json`);
  * the development machine's first 6 solves of each pot (`devtimes.json`);
  * a manifest and `run.ps1`;
* `tools/pcbusy534.ps1`: the busy check of 5.33, which now also finds a running chart check;
* `tools/pclock534.ps1`: the chart check takes the lock file of the 5.32 and 5.33 launchers (`EightMax-5.32-pc.lock`);
* `tools/validate_windows534.ps1`.

`kit523/common.ps1` and `kit525/common.ps1` accept a 5.34 build. No other existing tool changes its bytes.

**Kept byte for byte:**

* the round-2 kit of 5.33 (`kit533r`), its runner (`pc533r.js`), tools (`pf533r.js`, `pf533.js`), `pcbusy533.ps1`,
  `pclock533.ps1` and its launcher;
* the Stage A and three-way kits of 5.32 and their launchers;
* the flop sets of 5.30 to 5.32 and their tools;
* the 5.29 kit.

**Tests:**

* new: `tests/v534.test.js` (12 tests);
* the version lists of `v59` to `v519`, `v524`, `v525`, `v529` to `v533` add 5.34;
* `v520_win` and the workflow checks name `validate_windows534.ps1`;
* `v59`, `v511` and `v513` to `v519` read the release tree's `windows.yml` and now name `validate_windows534.ps1` and
  `Windows-validation-5.34.json` (the fault of the first build, above);
* `v525` expects the version line of `kit525/common.ps1` with 5.34 (the fault of the second build, above).

`.github/workflows/windows.yml` (release tree) runs `validate_windows534.ps1` and adds `v534` to its test list.

**Version:** `source/VERSION` is 5.34.

**Launchers:**

* `launchers/make_script534.py` writes `validate_windows534.ps1` and `Run 5.11 to 5.34 validation.bat`. The launcher
  runs the busy check of 5.34 first and stops with exit 3 if a long launcher runs.
* `Run 5.34 chart check on this PC.bat` starts `tools\kit534c\run.ps1`. That script runs the busy check of 5.34 and
  then takes the lock.

**Validation (not in the fingerprint):** `validation/5.34/` holds:

* `b0_534.sh` and `release534.py`;
* `power`: the power statement (`power534.py`, `power534.json`, its log, `classnames.json`);
* `check`: the independent recomputation (`g534check.py`), the synthetic data maker (`synth534.js`) and the three
  synthetic results, each from JavaScript and from Python;
* `chart-check-quick`: the quick trial (Linux, and Wine with the Windows Node.js);
* `keep-5.33.json`: the SHA-256 of the 5.33 files that must keep their bytes;
* the 5.33 baseline, the self-tests, the regression record, `linux-bin/mwcli` and the reproducible build.

**Repository:** `.github/workflows/eightmax-5.34-windows.yml` is new.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 7,202,816 | `653dd99461a2f406abd6928a8605e108849db2dece43466b6e585f6025845399` |
| `mwcli.exe` | 4,821,504 | `174a9a103e6993a64d2eb72a04724ec4f7dce04cecb1b94649f322c2ef65f347` |
| `gpustress.exe` | 2,819,584 | `f832dd8c453e83cab791ce1ce964f78ee7d9a8fc84e80930b529cbf2505afb37` |
| `eqtime.exe` | 2,967,552 | `4e44c4d3b6d62bcb1a49ea7ce2efe9f42f35372059855ac2b13e305182c97927` |
| `EightMax-Offline.html` | 2,831,135 | `1b0730a1f65f3e0842f38871178394ddc203090b46fe379be0f110ba09c89c90` |
| `validation/5.34/linux-bin/mwcli` | 4,100,952 | `e4ab5bd54499e835b37b26bf9ff2e0c7bf483c68f67464f4fb25a8d8bb01708d` |
| `release-5.34/linux-bin/eightmax` (beside the archive) | 6,303,776 | `3299c3e62ad21d45aef36d5c2228669a903b4d274e37aee1f1ecda4dd18ebdfa` |
| `release-5.34/linux-bin/eqtime` (beside the archive) | 2,193,616 | `b27281d296c47225ab85200a0a4701c64a8f7749865c428461e1bf4db0b5989a` |
| `release-5.34/linux-bin/gpustress` (beside the archive) | 2,020,472 | `3dbf576034dc0e4633fecd154233830b437a952f9745a633bda86c9f164cd2f5` |

Every artifact has the size of its 5.33 counterpart: only the version and the build identifier in them differ.

The reproducible build is recorded in `validation/5.34/reproducible-build-5.34.txt` and VALIDATION-5.34.md.

## Packaging

The command is:

```sh
python3 validation/5.34/release534.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>
```

It keeps every check of `release533.py`. In step 3 it also checks:

* no chart library is added;
* the chart-check kit matches its manifest. It holds 8 pots (7 of part 1, then UTG Raise 2, BB Call 1) and
  refset-5.34-v1: 164 distinct flops, none of the 5.26 reference and none of flopset-5.32-v1;
* `run.ps1` runs the busy check of 5.34 and takes the lock;
* the new launcher has CRLF line endings and carries the ESTIMATE, and the validation launcher runs the busy check of
  5.34;
* every file of `validation/5.34/keep-5.33.json` keeps its bytes, the library of pf-5.31-fs-v1 included;
* the plan has no amendment, and the reports are in the folder.

`validation/5.33/linux-bin/mwcli` moves into the archive delivered beside the release archive. This keeps the release
archive under the repository's 100 MiB limit.
