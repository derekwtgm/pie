# EightMax 5.28: build

Build `ee17ef09049f0c67` (`BUILD-INFO.json`), version 5.28. Built on the development machine (Linux, x86-64) with the
toolchain of BUILD-5.27.md. The toolchain was checked first: the delivered 5.27 archive was extracted into an empty
folder and rebuilt before any change; it gave build `d3f1902d4b844639` again, and its regression and self-tests were run
(VALIDATION-5.28.md, section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.27

**Native:** nothing. The engine, the hosts, mwcli, gpustress and eqtime are compiled from the 5.27 source; only the
build identifier embedded in them differs.

**Interface:**
* `web/lib_wide.js`: the trainer rule `trainer-rule-5.28-v1` (`EM.TRAINER_RULE`). Automatic chooses rbes for a raked
  heads-up flop study with Exact cards; an explicit rbes is accepted with a rake; the rule key is recorded on cash
  studies only.
* `web/lib_river.js`, `web/lib_river_ui.js`: the choice record carries the rule; the Automatic option names raked
  heads-up flops.
* `web/lib_deep.js`: the chart model `cash-5.28-pt-v1` (growth per pot type, `EM.DEEP_MODEL28PT`,
  `EM.DEEP_PT28_GROWTH`, `EM.isCashChartModel`); it refuses a straddle. `cash-5.20-v1`, `cash-5.27-sl-v1` and
  `pf-5.19-v1` train to the 5.27 bytes (B0 (i)).
* `web/lib_deeplib528.js` (new): library 5.28, 8 charts.
* `web/app.js`: the Library row of the Cash charts (`CASH_SHOWN_FIRST = '528'` by rule R3_first); a straddled custom
  chart is built with cash-5.20-v1.

**Tools:**
* new: `tools/gen_deep528.js` (library 5.28), `tools/cash_ui528.js` (browser check), `tools/threadlimit-lib.ps1` and
  `tools/threadlimit.ps1` (thread limit), `tools/validate_windows528.ps1`;
* changed for the thread limit: the kits `kit523/rbes1024.ps1`, `kit523/memory.ps1`, `kit525/uniform.ps1`,
  `kit525/group256.ps1`, `kit526/run.ps1`, `kit527/run.ps1` (`-Threads`), `tools/pc527.js` (sizes its pools from
  `EIGHTMAX_THREADS`), `tools/pf526.js` (three-way run);
* `kit523/common.ps1` and `kit525/common.ps1` accept a 5.28 build;
* `tools/pf_ui520.js` and `tools/cash_ui520.js` choose the 5.20 library before their 5.20 checks.

**Tests:** new `tests/v528.test.js` (16 tests). The version lists of `v59` to `v519`, `v524` and `v525` add 5.28;
`v520_win` and the workflow checks name `validate_windows528.ps1`; `v527` checks the kit's new sizing.
`.github/workflows/windows.yml` (release tree) runs `validate_windows528.ps1` and adds `v528` to its test list.

**Version:** `source/VERSION` is 5.28.

**Launchers:**
* `launchers/make_script528.py` writes `validate_windows528.ps1` and `Run 5.11 to 5.28 validation.bat`, which starts
  itself inside the thread limit.
* The PC launchers of 5.23 to 5.27 name the limit.
* The eqtime.exe launchers of 5.14 and 5.22 start eqtime.exe with the limit's affinity and `--jobs`.

**Validation (not in the fingerprint):** `validation/5.28/` holds:
* `b0_528.sh`, `release528.py`;
* `c3` (H3, G3a, G3c, range tables), `c5` (thread limit on Linux), `windows/rf`;
* `linux-bin/mwcli`, the self-tests, the regression record and the reproducible build.

**Repository:** `.github/workflows/windows.yml` at the root (release 2.9) is removed; `.github/workflows/
eightmax-5.28-windows.yml` is new.

**Earlier candidates were not released:** builds `739162822e7c1379`, `f83f5ff11693efb0` and `81e08dad74fa032f`.
* `739162822e7c1379` lacked the 5.28 version lists in the older tests and the release-tree workflow.
* `f83f5ff11693efb0` had a page error found by the 5.25 browser test: `const DL` was declared twice in `app.js`, and
  the page stopped loading. The fix renamed the cash accessor to `CDL`, ordered the Library row with the library shown
  first, added `tools/cash_ui528.js` to the tests, and added the held-out check to the note.
* `81e08dad74fa032f` passed B0 and the self-tests. Its regression run had 5 failures, all in older tests that asserted
  what 5.28 intentionally changes:
  * the 5.14 equal-time launcher line (now `--jobs %EM_JOBS%`, inside the thread limit);
  * the unknown-model message (now naming cash-5.28-pt-v1) in `v519` and `v520_chart`;
  * the reason for a raked turn study in `v522` (now trainer-rule-5.28-v1's reason);
  * the byte comparison of the 5.23 launchers in `v523` (now without the two thread-limit lines).

  Only those five test files changed (`validation/5.28/regression-candidate-81e08dad74fa032f.tap.gz`).

Every check was run again on `ee17ef09049f0c67`.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 7,163,904 | `5e72e8f1f6e78ed0274d354a72255109fb4cfb881a2d9641213dd31ee27f0ed0` |
| `mwcli.exe` | 4,821,504 | `dde4c6bff489a690230d7ca153b236c8c257748a46168b64aecf98ed294aea02` |
| `gpustress.exe` | 2,819,584 | `b23766b3fbdc61db738e33b151bb8f4beabcda1e8f9939707624e096dd8bd16a` |
| `eqtime.exe` | 2,967,552 | `0f2e90dfded07bf43b5537cb438fde1a5e9bce0be59f5c21d2185a8395742665` |
| `EightMax-Offline.html` | 2,791,923 | `5bbb30cd577ef5a31c219ddc7764c4eb86b23cb2fe9a850c692245a38ab41bd2` |
| `validation/5.28/linux-bin/mwcli` | 4,100,952 | `986e98f2451a70f5964cc728e457702d4ba336493eecd7eaf54fc383ba6f35c5` |
| `release-5.28/linux-bin/eightmax` (beside the archive) | 6,266,912 | `44ff2f34220460e89ad2fe980c6f32b9183e57705921d2ba808e1c42760d8764` |
| `release-5.28/linux-bin/eqtime` (beside the archive) | 2,193,616 | `76175d99878f484e0813bcb5b10b457225b97f800fdb21a32448a6b8ca0f2964` |
| `release-5.28/linux-bin/gpustress` (beside the archive) | 2,020,472 | `9a0bb842b8e4957fb294be90d7f886761401970112ec9e8465a760136ae73df7` |

The 5.28 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.28/reproducible-build-5.28.txt`).

## Packaging

`python3 validation/5.28/release528.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
follows the pattern of `release527.py`. In step 3 it also checks:
* the shipped page carries `trainer-rule-5.28-v1`, `cash-5.28-pt-v1`, library 5.28 and which library is shown first;
* every chart library keeps its bytes;
* the shipped `mwcli.exe` trains the page-made raked flop rbes study (20,000 updates, 512 MiB);
* the thread limit files and the 5.28 records are in the folder.

`validation/5.27/linux-bin/mwcli` moves into the archive delivered beside the release archive.
