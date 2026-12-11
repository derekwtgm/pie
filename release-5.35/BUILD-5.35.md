# EightMax 5.35: build

Build `2e68f567199245a4` (`BUILD-INFO.json`), version 5.35. It was built on the development machine (Linux, x86-64) with the
toolchain of BUILD-5.30.md.

**The toolchain was checked first.** The delivered 5.34 archive and the archive delivered beside it were extracted into
an empty folder. It was rebuilt before any change and gave build `93c7fae24fb09741` again: 5 of 5 artifacts byte for
byte. Its regression suite and self-tests were run (VALIDATION-5.35.md, section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.34

**Native:** nothing. The engine, the hosts, mwcli, gpustress and eqtime are compiled from the 5.34 source; only the
build identifier embedded in them differs.

**Interface:**

* **New:** `web/lib_deeplib535.js` (`EM.DEEP_LIB535`): the chart model pf-5.31-fs-v1-r2, the round-2 chart R2 of
  pf-5.31-fs-v1, six-max 25 bb only. It is written by `tools/pf535.js library`.
* **Changed:** `web/app.js`. Six-max 25 bb offers a third chart, "5.35 flop solves, round 2", with its note. The chart
  of 5.33 is now named "5.33 flop solves, round 1", and its note says that round 2 exists. The default follows
  `meta.first` of the round-2 library. A choice made earlier on the page (`dp.src6`: 518, 531 or 535) is kept.
* **Changed:** `tools/build.js` lists `lib_deeplib535` after `lib_deeplib531`.
* Every other file of `source/web` is the 5.34 file byte for byte, `lib_deeplib531.js` (round 1) included. B0 (p)
  builds the page without the new library and finds it passes the 5.33 browser check, as the 5.34 page does.

**Tools.** New:

* `tools/pf535.js`: the preconditions P1, P3 and P4 (`pre`), the table of R2 (`tables`), the two solves compared
  (`same`), the decision (`decide`), R2 beside R1 (`vsr1`) and the library (`library`);
* `tools/pf_ui535.js`: the browser check of the three-way chart choice (Chromium through Playwright);
* `tools/validate_windows535.ps1`.

`kit523/common.ps1` and `kit525/common.ps1` accept a 5.35 build. No other existing tool changes its bytes: R2 is solved
and judged by `tools/pf533.js` (`chart`, `rules`, `changes`), unchanged.

**Kept byte for byte** (`validation/5.35/keep-5.34.json`, 40 files):

* every chart library of 5.34 and the engine `lib_deep.js`;
* the chart-check kit of 5.34 (`kit534c`), its runner, tools, busy check, lock and launcher;
* the round-2 kit of 5.33 (`kit533r`), its runner, tools, busy check, lock and launcher;
* the tools of 5.33 that 5.35 uses (`pf533.js`, `pf526.js`, `pf519.js`, `pf530.js`, `pf532a.js`);
* `validate_windows534.ps1` and its launcher, and the Defender allow tool.

**Tests:**

* new: `tests/v535.test.js` (12 tests);
* the version lists of `v59` to `v519`, `v524`, `v525`, `v529` to `v534` add 5.35;
* `v520_win` and the workflow checks name `validate_windows535.ps1`;
* `v530` to `v534`, which list the web files or the chart libraries, accept `lib_deeplib535.js` (and `app.js`, and
  the one line of `build.js`) as the files 5.35 adds or changes. `v533` runs the browser check of 5.35 when the
  round-2 library is present (`pf_ui533.js` keeps its bytes).

`.github/workflows/windows.yml` (release tree) runs `validate_windows535.ps1` and adds `v535` to its test list.

**Version:** `source/VERSION` is 5.35.

**Launchers:** `launchers/make_script535.py` writes `validate_windows535.ps1` and `Run 5.11 to 5.35 validation.bat`.
The launcher runs the busy check of 5.34 first and stops with exit 3 if a long launcher runs. No new PC launcher: R2 is
solved here in about 24 seconds.

**Validation (not in the fingerprint):** `validation/5.35/` holds:

* `b0_535.sh` and `release535.py`;
* `inputs`: the round-2 values of your PC (`round2-values.json`, copied from your round-2 zip) and the G534 result of
  5.34 (`g534.json`);
* `chart`: the records of R2 (the preconditions, the table, the chart, the two solves compared, the rules, the Python
  recomputation of the distances, the decision, the changes);
* `check`: the independent recomputations (`p2check.py`, `dcheck.py`);
* `ui535.json`: the browser check of the built page;
* `keep-5.34.json`, the 5.34 baseline, the self-tests, the regression record, `linux-bin/mwcli` and the reproducible
  build.

**Repository:** `.github/workflows/eightmax-5.35-windows.yml` is new.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 7,241,728 | `931d54a3d41527ce3b6d8bd8ef112b94a33c1f36d7a78b5cdf9a647098128452` |
| `mwcli.exe` | 4,821,504 | `621f81b13ddfd69b30ad144f3a6f83dabadb167b578ef6352e1704f6cf43a841` |
| `gpustress.exe` | 2,819,584 | `67eaab9e58ef048ec17dc1dec0f71ef1752d22683aed6b934b6d65be07f70c2b` |
| `eqtime.exe` | 2,967,552 | `e848839deaf028368557eb69bd459a7e9ab3bd111981e7927469e063d97db525` |
| `EightMax-Offline.html` | 2,869,935 | `77824476f6d583ec517a969c2d11f4d3258fdb0214f5776631fec38ef55084f7` |
| `validation/5.35/linux-bin/mwcli` | 4,100,952 | `28c32ebe60e17a069703a3502ea8eb2b56022e5b7c9e30ac14907d0651666e58` |
| `release-5.35/linux-bin/eightmax` (beside the archive) | 6,344,736 | `16d00f64c79c556f2801c6a018f0bfa1a54d362f8b1821a51e844bdfbdcd8cc0` |
| `release-5.35/linux-bin/eqtime` (beside the archive) | 2,193,616 | `d727b5a66926948e679e484c30bb35f25de29c96012eaa8ac9502fd6c69c1941` |
| `release-5.35/linux-bin/gpustress` (beside the archive) | 2,020,472 | `988562eacdf96386c062f901173f7e2159d98b07268652828d0ca3a1484232a3` |

`mwcli.exe`, `gpustress.exe`, `eqtime.exe`, the Linux `mwcli`, `eqtime` and `gpustress` have the sizes of their 5.34
counterparts: only the version and the build identifier in them differ. The offline page is 38,800 bytes larger: the
round-2 library (34,993 bytes) and the third chart choice in `app.js`. `EightMax.exe` and the Linux `eightmax` embed the
page and grow by 38,912 and 40,960 bytes.

The reproducible build is recorded in `validation/5.35/reproducible-build-5.35.txt` and VALIDATION-5.35.md.

## Packaging

The command is:

```sh
python3 validation/5.35/release535.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>
```

It keeps every check of `release534.py`. In step 3 it also checks:

* exactly one chart library is added, `lib_deeplib535.js`, at the SHA-256 this release measured. It carries
  pf-5.31-fs-v1-r2, chart R2, round 2, six-max 25 bb, 8 pots, and is shown first exactly as
  `validation/5.35/chart/decision.json` says;
* the page carries it and the third chart choice;
* the preconditions passed, the two solves were the same, the state's SHA-256 is the one recorded, and the browser
  check passed;
* the validation launcher has CRLF line endings and runs the busy check of 5.34;
* every file of `validation/5.35/keep-5.34.json` keeps its bytes, the library of round 1 included;
* the plan has no amendment, and the records and reports are in the folder.

The checks of 5.30 and 5.34 that list the chart libraries now allow exactly the new library.

Two files move into the archive delivered beside the release archive, to keep the release archive under the
repository's 100 MiB limit:

* `validation/5.34/linux-bin/mwcli`;
* `validation/5.35/chart/chart-R2.state` (1.9 MB). Nothing in the release archive needs it: the library and the
  validation read `chart-R2.json`, and `same.json` records the state's SHA-256. The tests check a state solved again
  against that SHA-256.
