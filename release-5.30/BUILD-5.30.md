# EightMax 5.30: build

Build `87b7251e9c99653f` (`BUILD-INFO.json`), version 5.30. Built on the development machine (Linux, x86-64) with the
toolchain of BUILD-5.29.md.

**The toolchain was checked first:**
* the delivered 5.29 archive was extracted into an empty folder and rebuilt before any change;
* it gave build `56cd95a5373d0269` again, byte for byte (5 of 5 artifacts);
* its regression and self-tests were run (VALIDATION-5.30.md, section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.29

**Native:** nothing. The engine, the hosts, mwcli, gpustress and eqtime are compiled from the 5.29 source; only the
build identifier embedded in them differs.

**Interface:** nothing. `web/` is byte for byte the 5.29 source (B0 (c)). No chart model, chart library or page control
is added: the 5.18 libraries stay first.

**Tools:**
* new: `tools/pf530.js`, which covers items 10 and 11:
  * the exact flop equities;
  * rule P10;
  * the sets and rule S10;
  * the generality check and the composition;
  * the item 11 solves, which are resumable and run `tools/pf519.js flop` unchanged;
  * rules P11, V11 and A11;
  * the diagnostic written after item 11;
* new: `tools/kit530/flopset.json`, the fixed flop set `flopset-5.30-v1`: two sets of 64 flops with whole weights;
* new: `tools/validate_windows530.ps1`;
* `kit523/common.ps1` and `kit525/common.ps1` accept a 5.30 build.

**Tests:**
* new: `tests/v530.test.js` (12 tests);
* the version lists of `v59` to `v519`, `v524`, `v525` and `v529` add 5.30;
* `v520_win` and the workflow checks name `validate_windows530.ps1`.

`.github/workflows/windows.yml` (release tree) runs `validate_windows530.ps1` and adds `v530` to its test list.

**Version:** `source/VERSION` is 5.30.

**Launchers:** `launchers/make_script530.py` writes `validate_windows530.ps1` and `Run 5.11 to 5.30 validation.bat`.
That launcher starts itself inside the thread limit of 5.28. No new long-run kit: 5.30 needs no long run on your PC.

**Validation (not in the fingerprint):** `validation/5.30/` holds:
* `b0_530.sh` and `release530.py`;
* `item10`:
  * the exact equities' metadata, P10, the sets, the composition and the generality check;
  * `equity.bin`, 23.7 MB, travels in the archive delivered beside the release archive;
* `item11`: the report, the logs, the diagnostic and `flop-results.tar.gz` (all 131 solves);
* the 5.29 baseline: `baseline-5.29.txt`, the self-tests, the regression record and the rerun of its two failed tests
  alone;
* `linux-bin/mwcli`, the self-tests, the regression record and the reproducible build.

**Repository:** `.github/workflows/eightmax-5.30-windows.yml` is new.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 7,165,440 | `68b9a49e92ec697e3ff484027bb3177c4fe826432c4aba4a00c475de7144c91a` |
| `mwcli.exe` | 4,821,504 | `18acac73b06ac5ce042be99a1c0a8793a2a67b9a23e5b2c093a720bdb210678c` |
| `gpustress.exe` | 2,819,584 | `0c11d7718af91c3cce59954c2bd887933b4885aa3e5782953c2aadc0a535fbb1` |
| `eqtime.exe` | 2,967,552 | `9932704698fb11bc0250f94acf7c7360e6e4d2685b29caec502a9929f5bcc353` |
| `EightMax-Offline.html` | 2,793,727 | `b4cd5a8b37a6629e59b739735f7fe2ccfa31fabc7a585ba1b9756cd6edeb0aa6` |
| `validation/5.30/linux-bin/mwcli` | 4,100,952 | `f609741ff3ffa1c11b29b7c1fca61fd3d8111a9130cfa52bdec51ecf08527ad4` |
| `release-5.30/linux-bin/eightmax` (beside the archive) | 6,266,912 | `4ee61f42ccd5ebc77b82c111d9a0bfd9cdfa10786202a1e1de61d525bd06c824` |
| `release-5.30/linux-bin/eqtime` (beside the archive) | 2,193,616 | `5112a12224977f10143a51291f4013f8a7a3f186fcda797a9dd558798992772f` |
| `release-5.30/linux-bin/gpustress` (beside the archive) | 2,020,472 | `91796d56df480b8aae1deab64c86655dc2f55a834a42a4ad7626a62d221752de` |

The 5.30 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.30/reproducible-build-5.30.txt`).

## Packaging

`python3 validation/5.30/release530.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
follows the pattern of `release529.py`. In step 3 it also checks:
* the shipped page and the chart libraries carry nothing of 5.30;
* the set of chart libraries is that of 5.29, every library with its bytes;
* `kit530/flopset.json` is two disjoint sets of 64 flops, whole weights adding up to 22,100 each, none of the 164
  reference flops;
* the 5.29 three-way kit keeps its bytes;
* the plan has no amendment;
* P10 passed, P11 passed;
* `EXTENSION-PROPOSAL-5.30.md` is in the folder if and only if item 11 passed;
* the plan, the reports and the evidence of items 10 and 11 are in the folder.

Two files move into the archive delivered beside the release archive:
* `validation/5.29/linux-bin/mwcli`;
* `validation/5.30/item10/equity.bin`.
