# EightMax 5.33: build

Build `fe2d163df4f1eb4a` (`BUILD-INFO.json`), version 5.33. It was built on the development machine (Linux, x86-64) with
the toolchain of BUILD-5.30.md.

**The toolchain was checked first.** The delivered 5.32 archive and the archive delivered beside it were extracted into
an empty folder. It was rebuilt before any change and gave build `a1b8c70b51535672` again, byte for byte. Its regression
suite and self-tests were run (VALIDATION-5.33.md, section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.32

**Native:** nothing. The engine, the hosts, mwcli, gpustress and eqtime are compiled from the 5.32 source; only the
build identifier embedded in them differs.

**Interface:**

* `web/lib_deeplib531.js` is new: EM.DEEP_LIB531, the chart model pf-5.31-fs-v1, six-max 25 bb only, `first: false`.
* `web/app.js`:
  * six-max 25 bb has a "Chart" row: 5.18, or 5.33 flop solves, marked experimental unless the library shows it first;
  * a note under the chart says which pots use flop solves, which keep the estimate, and their shares of deals;
  * the 5.18 view points to the choice;
  * the choice is remembered (`dp.src6`).
* `tools/build.js` lists `lib_deeplib531` after `lib_deeplib528`.

Every other web source is the 5.32 file byte for byte (B0 (b)). `web/lib_deep.js` is unchanged: the values enter through
the `solved` table of pf-5.19-v1.

**Tools (new; no existing tool changes its bytes, apart from the two version lists below):**

* `tools/pf533.js`: the corrections (tables), the charts, rules F2 to F4, the round-2 estimate, the decision, the changes
  against 5.18 (step 5), the Stage B proposal (step 6) and the library;
* `tools/pf533r.js`, `tools/pc533r.js` and `tools/kit533r/` (round 2): the 7 pots at the ranges of R1, flopset-5.32-v1,
  your PC's Stage A seconds (`times.json`), a manifest and `run.ps1`;
* `tools/pcbusy533.ps1`: is a long EightMax launcher running on this PC (Win32_Process command lines)? With `-Check` it
  refuses with exit 3 and the reason;
* `tools/pclock533.ps1`: round 2 takes the lock file of the 5.32 launchers (`EightMax-5.32-pc.lock`);
* `tools/pf_ui533.js`: the browser check of the page (Playwright);
* `tools/validate_windows533.ps1`;
* `kit523/common.ps1` and `kit525/common.ps1` accept a 5.33 build.

Kept byte for byte:

* the Stage A and three-way kits of 5.32 (`kit532a`, `kit532t`), their runners (`pc532a.js`, `pc532t.js`) and tools
  (`pf532a.js`, `pf532t.js`), `pclock532.ps1`, and both launchers;
* the flop sets of 5.30 to 5.32 and their tools;
* the 5.29 kit.

**Tests:**

* new: `tests/v533.test.js` (16 tests);
* the version lists of `v59` to `v519`, `v524`, `v525`, `v529`, `v530`, `v531` and `v532` add 5.33;
* `v520_win` and the workflow checks name `validate_windows533.ps1`;
* `v530`, `v531` and `v532` used to check that the page holds no other chart library and nothing of pf-5.31-fs-v1. They
  now allow exactly `lib_deeplib531.js`, and their B0 comparisons skip `app.js` and that library. `v533` compares both
  with 5.32 instead.

`.github/workflows/windows.yml` (release tree) runs `validate_windows533.ps1` and adds `v533` to its test list.

**Version:** `source/VERSION` is 5.33.

**Launchers:**

* `launchers/make_script533.py` writes `validate_windows533.ps1` and `Run 5.11 to 5.33 validation.bat`. The launcher now
  runs the busy check first and stops with exit 3 if a long launcher runs.
* `Run 5.33 round 2 on this PC.bat` starts `tools\kit533r\run.ps1`, which runs the busy check and takes the lock.

**Validation (not in the fingerprint):** `validation/5.33/` holds:

* `b0_533.sh` and `release533.py`;
* `stageA`: your report, values, summary and progress log, kept byte for byte;
* `stageA-check`: the independent recomputation (`f6check.py`, `f6check.json`, `classnames.json`);
* `chart`: the tables, the charts C1, C2 and R1 with their states, `rules.json`, `round2-estimate.json`, `decision.json`
  and `changes.json`;
* `round2-quick`: the quick trial (Linux, and Wine with the Windows Node.js);
* `stageB`: `stageB.json`, the pots and the three charts E. Their states are beside the archive;
* the 5.32 baseline, the self-tests, the regression record, the browser check, `linux-bin/mwcli` and the reproducible
  build.

**Repository:** `.github/workflows/eightmax-5.33-windows.yml` is new.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 7,202,816 | `ebb5d5e8e65b404d1a21aedc158dc165aee020d301a93c14aee01f7e2c1d67bf` |
| `mwcli.exe` | 4,821,504 | `785e0734af260f47a638e9979775419b7f73e18ebb3996c6b02d20a2c2217b07` |
| `gpustress.exe` | 2,819,584 | `f2bedff4291baae3879dac2eeada5f75bd441b8b3996da5365442483544e0be2` |
| `eqtime.exe` | 2,967,552 | `86bbfa3f88c239404c71edf81c47d9c4c6c0f203c3c357a12ceb4add741f7c09` |
| `EightMax-Offline.html` | 2,831,135 | `1730bee3d554d4315d34f8fa9b38cbb2fc5d916233f080ed6b1379b0adba762b` |
| `validation/5.33/linux-bin/mwcli` | 4,100,952 | `769f67801ae948fd47914b6eea957fa842825c3d3afb6160dbbacf48dea45490` |
| `release-5.33/linux-bin/eightmax` (beside the archive) | 6,303,776 | `53b4441a519beef3c3ce26b4f5cfd942acd6408bdfcb2c2c772d4fa2406ace38` |
| `release-5.33/linux-bin/eqtime` (beside the archive) | 2,193,616 | `9e26eb14e585635441453a5da527e1e3abfa57e97ce71287a5aedae818b69b26` |
| `release-5.33/linux-bin/gpustress` (beside the archive) | 2,020,472 | `4c95f4f776b9e0ee22accda7455b156a1bac2b04d883026339ccadb5a4772839` |

`EightMax.exe` is larger than in 5.32 (7,202,816 bytes against 7,165,440) because it embeds the page, which now carries
the new library.

The reproducible build is recorded in `validation/5.33/reproducible-build-5.33.txt` and VALIDATION-5.33.md.

## Packaging

The command is:

```sh
python3 validation/5.33/release533.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>
```

It keeps every check of `release532.py`. In step 3 it also checks:

* the page carries EM.DEEP_LIB531, pf-5.31-fs-v1 and the chart choice;
* the library has this release's SHA-256, six-max 25 bb only and 8 pots, and its `first` agrees with `decision.json`;
* the other chart libraries keep their bytes, and no other library is shipped;
* the round-2 kit matches its manifest: 7 pots, flopset-5.32-v1;
* `run.ps1` runs the busy check and takes the lock;
* both new launchers have CRLF line endings, and the validation launcher runs the busy check;
* the 5.32 kits and launchers keep their bytes;
* the plan has no amendment, F6 passed, and the reports are in the folder.

The checks of 5.30 to 5.32 that the page holds no chart of 5.31 or 5.32 now allow exactly that library.

Four more files move into the archive delivered beside the release archive: `validation/5.32/linux-bin/mwcli` and the
three Stage B chart E states. This keeps the release archive under the repository's 100 MiB limit.
