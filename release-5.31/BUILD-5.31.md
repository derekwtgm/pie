# EightMax 5.31: build

Build `bdf1064554ad8e33` (`BUILD-INFO.json`), version 5.31. Built on the development machine (Linux, x86-64) with the
toolchain of BUILD-5.30.md.

**The toolchain was checked first:**
* the delivered 5.30 archive was extracted into an empty folder and rebuilt before any change;
* it gave build `87b7251e9c99653f` again, byte for byte (5 of 5 artifacts);
* its regression and self-tests were run (VALIDATION-5.31.md, section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.30

**Native:** nothing. The engine, the hosts, mwcli, gpustress and eqtime are compiled from the 5.30 source (which is the
5.29 source); only the build identifier embedded in them differs.

**Interface:** nothing. `web/` is byte for byte the 5.30 source (B0 (b)). No chart model, chart library or page control
is added: the 5.18 libraries stay first.

**Tools:**
* new: `tools/pf531.js`, which covers items 1 to 5:
  * the strata and their exact weight shares (`spotcheck`, `sets`);
  * the k-medoids of `tools/pf530.js`, run inside each stratum, the flops of each stratum allocated by largest
    remainder;
  * rules P10 and S10, the five worst classes, the composition and the correlation of the two sets' errors;
  * the generality check on the eight pots of 5.30 (`general`);
  * the item 11 solves (`solve`), resumable, through `tools/pf519.js flop` unchanged, and rules P11, V11 and A11
    (`bench`);
  * the comparison with the 5.30 solves of the shared flops (`same530`) and decision D531 (`decide`);
* new: `tools/kit531/flopset.json`, the fixed flop set `flopset-5.31-v1`: two sets of 64 flops (11 paired, 3 monotone,
  30 two-tone, 20 rainbow), whole weights, each flop tagged with its stratum;
* new: `tools/validate_windows531.ps1`;
* `kit523/common.ps1` and `kit525/common.ps1` accept a 5.31 build;
* unchanged: `tools/pf530.js` and `tools/kit530/flopset.json` (flopset-5.30-v1).

**Tests:**
* new: `tests/v531.test.js` (17 tests);
* the version lists of `v59` to `v519`, `v524`, `v525`, `v529` and `v530` add 5.31;
* `v520_win` and the workflow checks name `validate_windows531.ps1`.

`.github/workflows/windows.yml` (release tree) runs `validate_windows531.ps1` and adds `v531` to its test list.

**Version:** `source/VERSION` is 5.31.

**Launchers:** `launchers/make_script531.py` writes `validate_windows531.ps1` and `Run 5.11 to 5.31 validation.bat`.
That launcher starts itself inside the thread limit of 5.28. No new long-run kit: 5.31 needs no long run on your PC.

**Validation (not in the fingerprint):** `validation/5.31/` holds:
* `b0_531.sh` and `release531.py`;
* `item10`: the spot checks of the stored 5.30 equities, P10, the sets, the composition, the generality check and its
  comparison with 5.30;
* `item11`: the report, the logs, the bias diagnostic, the comparison of the shared flops with 5.30, decision D531 and
  `flop-results.tar.gz` (all 131 solves);
* the 5.30 baseline: `baseline-5.30.txt`, the self-tests and the regression record (no test failed, so nothing was run again);
* `linux-bin/mwcli`, the self-tests, the regression record and the reproducible build.

The exact equities used are those of 5.30 (`validation/5.30/item10/equity.bin`, 23.7 MB), which travel in the archive
delivered beside the release archive.

**Repository:** `.github/workflows/eightmax-5.31-windows.yml` is new.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 7,165,440 | `94739c5248ef3c0aa776d38291c92a67514fedbdcb018fa660ef57399257d9b9` |
| `mwcli.exe` | 4,821,504 | `b27ab8e90bdcd9f7f448b91d8ed435895d0b354422da315166d99e9a6def162a` |
| `gpustress.exe` | 2,819,584 | `161d7ebe42cd577b2156e3b538b74bcb32501dbb6269f9524d62c6bb2c149d9e` |
| `eqtime.exe` | 2,967,552 | `e9aa9f3230aec51a2a75a62a4be88459ce9d823773059db849890955bf716deb` |
| `EightMax-Offline.html` | 2,793,727 | `658c46746229a3ba0b6e44586e51dd0c862b5d86c182dbcd32d40d7cfc66f82b` |
| `validation/5.31/linux-bin/mwcli` | 4,100,952 | `30a49d3493eb027b1f257daa3cd0b7b87ad84b910f4463a07a01ced1dabd6460` |
| `release-5.31/linux-bin/eightmax` (beside the archive) | 6,266,912 | `7aa2ed9022daefc42213ed453eea7f15516c3b4139b1ef72ae60b9bb4f273b7b` |
| `release-5.31/linux-bin/eqtime` (beside the archive) | 2,193,616 | `32dab5003fd3b9b33641aea3f1910c4ef6075e2f0e50fdf99c8494d7e4d9844f` |
| `release-5.31/linux-bin/gpustress` (beside the archive) | 2,020,472 | `53e324159de4cc60bbfeb8745df7e106737ffe900a0fa6d463610d02973560b4` |

The 5.31 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.31/reproducible-build-5.31.txt`).

## Packaging

`python3 validation/5.31/release531.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
follows the pattern of `release530.py`. In step 3 it also checks:
* the shipped page and the chart libraries carry nothing of 5.31, and nothing of flopset-5.31-v1 or pf-5.31-fs-v1;
* the set of chart libraries is that of 5.30, every library with its bytes;
* `kit531/flopset.json` is two disjoint sets of 64 flops, 11 / 3 / 30 / 20 by stratum, each flop's stratum that of its
  texture, the weights of each stratum adding up to its raw weight (22,100 in all), none of the 164 reference flops;
* `kit530/flopset.json`, `tools/pf530.js` and the 5.29 three-way kit keep their bytes;
* the plan has no amendment;
* P10 passed, P11 passed, and the decision recorded is D531's;
* the plan, the reports and the evidence of items 1 to 5 are in the folder.

Two files move into the archive delivered beside the release archive:
* `validation/5.30/linux-bin/mwcli`;
* `validation/5.30/item10/equity.bin`.
