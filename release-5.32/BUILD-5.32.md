# EightMax 5.32: build

Build `a1b8c70b51535672` (`BUILD-INFO.json`), version 5.32. Built on the development machine (Linux, x86-64) with the
toolchain of BUILD-5.30.md.

**The toolchain was checked first:**
* the delivered 5.31 archive was extracted into an empty folder and rebuilt before any change;
* it gave build `bdf1064554ad8e33` again, byte for byte (5 of 5 artifacts);
* its regression and self-tests were run (VALIDATION-5.32.md, section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.31

**Native:** nothing. The engine, the hosts, mwcli, gpustress and eqtime are compiled from the 5.31 source; only the
build identifier embedded in them differs.

**Interface:** nothing. `web/` is byte for byte the 5.31 source (B0 (b)). No chart model, chart library or page control
is added: the 5.18 libraries stay first.

**Tools (all new; no existing tool changes its bytes):**
* `tools/pf532.js` (part 1):
  * the strata of texture by high-card group (A, K, QJ, T9), their exact weight shares, and the merge rule for a group
    that gets no flop;
  * the k-medoids of `tools/pf530.js`, run inside each stratum;
  * item 10 (P10, S10), the generality check on the eight pots, item 11 (P11, V11, A11) through `tools/pf519.js flop`
    unchanged, the comparison with the 5.31 solves of the shared flops, and decision D532;
* `tools/kit532/flopset.json`: the fixed flop set `flopset-5.32-v1` (two disjoint sets of 64 flops);
* `tools/pf532a.js`, `tools/pc532a.js` and `tools/kit532a/` (part 2, Stage A): the 7 pots, the retained flop set, the
  164 reference flops, the development machine's solve times, a manifest of SHA-256 sums and `run.ps1`;
* `tools/pf532t.js`, `tools/pc532t.js` and `tools/kit532t/` (part 3): the model pf-5.32-3r-v1, its fit, the 8 test pots,
  the 32 test flops, a manifest and `run.ps1`;
* `tools/pclock532.ps1`: the lock the two long launchers share;
* `tools/validate_windows532.ps1`;
* `kit523/common.ps1` and `kit525/common.ps1` accept a 5.32 build.

Kept byte for byte: `tools/pf530.js`, `tools/pf531.js`, `tools/kit530/`, `tools/kit531/` and the 5.29 kit.

**Tests:**
* new: `tests/v532.test.js` (19 tests);
* the version lists of `v59` to `v519`, `v524`, `v525`, `v529`, `v530` and `v531` add 5.32;
* `v520_win` and the workflow checks name `validate_windows532.ps1`.

`.github/workflows/windows.yml` (release tree) runs `validate_windows532.ps1` and adds `v532` to its test list.

**Version:** `source/VERSION` is 5.32.

**Launchers:**
* `launchers/make_script532.py` writes `validate_windows532.ps1` and `Run 5.11 to 5.32 validation.bat`;
* `Run 5.32 Stage A on this PC.bat` starts `tools\kit532a\run.ps1`;
* `Run 5.32 three-way test on this PC.bat` starts `tools\kit532t\run.ps1`.

All three start inside the thread limit of 5.28.

**Validation (not in the fingerprint):** `validation/5.32/` holds:
* `b0_532.sh` and `release532.py`;
* `item10`: the spot checks, P10, the sets, the composition, the generality check;
* `item11`: the report, the logs, the bias diagnostic, the comparison of the shared flops with 5.31, decision D532 and
  `flop-results.tar.gz`;
* `stageA`: the development machine's timing log and the quick trials (Linux, Wine, interrupted);
* `threeway`: a byte copy of your 5.29 results zip, the fit, P532 (`zero.json`), the test pots and flops, and the
  quick trials;
* the 5.31 baseline: `baseline-5.31.txt`, the self-tests and the regression record;
* `linux-bin/mwcli`, the self-tests, the regression record and the reproducible build.

**Repository:** `.github/workflows/eightmax-5.32-windows.yml` is new.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 7,165,440 | `70fdf530f4507cc096fda50d709feba3b686bfbbdc180a99095fc6dd846e2fbb` |
| `mwcli.exe` | 4,821,504 | `0ac655b6eecfd8a2e9dbd95d5d20a30f5935cd73ebc0c109229ad6a67ee5c3f2` |
| `gpustress.exe` | 2,819,584 | `ede81ed8c09fa2127bd7c3246404eab2dd79a818d3b7446e32418607b5769088` |
| `eqtime.exe` | 2,967,552 | `9b6b981a07cc9277b39076b211774fb5f9bd224de0a341fed501d8b762b9e209` |
| `EightMax-Offline.html` | 2,793,727 | `2ba0ad03277e6fd48609de06b0f815a97d71c0abc45619c60e39934b7f25a3ef` |
| `validation/5.32/linux-bin/mwcli` | 4,100,952 | `d334b0ab8f06ea16058f5d6001f4b8e07a8198a23c99d213b3ac7aab9f556523` |
| `release-5.32/linux-bin/eightmax` (beside the archive) | 6,266,912 | `fae989ade04971c2e84e292510a6a8c3f794c55b990fb58b016c0b9be79369b3` |
| `release-5.32/linux-bin/eqtime` (beside the archive) | 2,193,616 | `faf925c7f953750ec72a542a73204e6d1bc1542847ae73e622e53debaa317c85` |
| `release-5.32/linux-bin/gpustress` (beside the archive) | 2,020,472 | `75a7e2e1711dfa175dd4c855a3265d79adeed9b2f15c2f86dac1a483ac152e6f` |

The 5.32 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.32/reproducible-build-5.32.txt`).

Two earlier builds of 5.32 are not the delivered one. Their programs differ from the delivered ones only in the build
identifier:
* `0860c49cce0b12b2`: eight test files were corrected after its regression run (VALIDATION-5.32.md, section 4). Never
  pushed.
* `810857084c610c67`: pushed to the branch (commit `69cdf5a`) and run on the hosted Windows runner. One check of the
  new section "5.32" of `validate_windows532.ps1` failed there (WINDOWS-CI-5.32.md). The check was corrected in
  `launchers/make_script532.py`, which writes the script, and the tree was built again.

## Packaging

`python3 validation/5.32/release532.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
follows the pattern of `release531.py`, keeping every 5.31 check. In step 3 it also checks:
* the shipped page and the chart libraries carry nothing of 5.32, and nothing of pf-5.32-3r-v1;
* the set of chart libraries is that of 5.31, every library with its bytes;
* `kit532/flopset.json` is two disjoint sets of 64 flops, each stratum at its allocation and its raw weight (22,100 in
  all), none of the 164 reference flops;
* the Stage A kit matches its manifest and its sets are those of the set decision D532 kept;
* the three-way kit matches its manifest: 8 pots, 32 flops, model pf-5.32-3r-v1;
* `kit530/`, `kit531/`, `pf530.js`, `pf531.js` and the 5.29 three-way kit keep their bytes;
* P10 and P11 passed, and the decision recorded is D532's;
* the plan, the reports and the evidence are in the folder.

One more file moves into the archive delivered beside the release archive: `validation/5.31/linux-bin/mwcli`.
