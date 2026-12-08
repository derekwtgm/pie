# EightMax 5.32: build

Build `810857084c610c67` (`BUILD-INFO.json`), version 5.32. Built on the development machine (Linux, x86-64) with the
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
| `EightMax.exe` | 7,165,440 | `1531f9105b7192847029dc06e4d8cc70b924d68d869b1d16719f96a69d9bde18` |
| `mwcli.exe` | 4,821,504 | `7a75f706477fd6ecf7719468cd3f05bbc9bd9bf4c35f6155b0918d878b3212ca` |
| `gpustress.exe` | 2,819,584 | `906fe128aff9a4cfa499a9b57e3fe95f27b86282621f14d825acb7879c79b52b` |
| `eqtime.exe` | 2,967,552 | `3cbf07a8e751a3f967682d653f61c2b6c279040ec52f20d6ec7af0e2645bbba1` |
| `EightMax-Offline.html` | 2,793,727 | `9232b4ce6de22bd0812053d9a36d9cee030e81723c6fb2637945b0375b61cb53` |
| `validation/5.32/linux-bin/mwcli` | 4,100,952 | `ca60ad8b754b3e43d5a40ffb7e9ae4bba0457d5cb1bc2189cd3f7ddd2bd9b876` |
| `release-5.32/linux-bin/eightmax` (beside the archive) | 6,266,912 | `95e3d4b32a59fa3307f186d09c61f30f0072a95446518772c821f95d2a58db15` |
| `release-5.32/linux-bin/eqtime` (beside the archive) | 2,193,616 | `bf27a1bb53804cdd369b358aab51957d66145fa4a12d0b4d040129b0b7515578` |
| `release-5.32/linux-bin/gpustress` (beside the archive) | 2,020,472 | `765575543c7e1e84074282619bcc699b5cf21312bda4785535c8ac4d38bae553` |

The 5.32 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.32/reproducible-build-5.32.txt`).

A first build, `0860c49cce0b12b2`, was not delivered. Eight test files were corrected after its regression run (see
VALIDATION-5.32.md, section 4), and the tree was built again. Its programs differ from the delivered ones only in the
build identifier.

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
