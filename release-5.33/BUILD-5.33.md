# EightMax 5.33: build

Build `c120f595c7f7c533` (`BUILD-INFO.json`), version 5.33. It was built on the development machine (Linux, x86-64) with
the toolchain of BUILD-5.30.md.

**This is the second build of 5.33.** The first, `fe2d163df4f1eb4a`, passed every check on this machine, but its
hosted Windows run failed two checks of the new section "5.33" of `validate_windows533.ps1` (WINDOWS-CI-5.33.md, run
1). Both faults were in that script, which `launchers/make_script533.py` writes; the fix changed it in three places.
`v533` gained a 17th test that finds both faults. Tools and tests are part of the build fingerprint, so the tree was
built again, and every check was run again on the new build (VALIDATION-5.33.md). No program source changed.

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

* new: `tests/v533.test.js` (17 tests);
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
| `EightMax.exe` | 7,202,816 | `f7d13a13afc9b31b10f1a4b9eafb089dad1aea841f8cbc9182f414b9f9b7f48d` |
| `mwcli.exe` | 4,821,504 | `405ebc303ec048be52523badc407fed3817cfb27f99c3f9728f903c13bcb1d0c` |
| `gpustress.exe` | 2,819,584 | `97af8bcdab077bd4065c910c9dd44e1b16162d165f00519dceb721b7764bbe55` |
| `eqtime.exe` | 2,967,552 | `4ad67f94a4bc4b32320aca87004794024ad58faf41dac40f814aca21c7a74657` |
| `EightMax-Offline.html` | 2,831,135 | `0be0206c027380ef0ba0ac227f9805f37a5f30f2c09d8a2274cf94f9b5b6d2a4` |
| `validation/5.33/linux-bin/mwcli` | 4,100,952 | `cf4ab71aeb29cf4aa658fd773f26e3ab2cab6864dd7c909015d6be116f62d3d6` |
| `release-5.33/linux-bin/eightmax` (beside the archive) | 6,303,776 | `a64be01d493af3d9d53ec15ea7123911997ab2f1f933fee288ce4a6ba3773a9e` |
| `release-5.33/linux-bin/eqtime` (beside the archive) | 2,193,616 | `71a5cdd0747a0d9a71c176f8e3bc9e8f9d7ce89ee5ffd9cc0cc4ed4fba484876` |
| `release-5.33/linux-bin/gpustress` (beside the archive) | 2,020,472 | `e05c6568e1a49a2f20366030840c53e51549fecde9d8e779e83d6b4333a0d477` |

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
