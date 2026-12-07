# EightMax 5.29: build

Build `56cd95a5373d0269` (`BUILD-INFO.json`), version 5.29. Built on the development machine (Linux, x86-64) with the toolchain of
BUILD-5.28.md.

**The toolchain was checked first:**
* the delivered 5.28 archive was extracted into an empty folder and rebuilt before any change;
* it gave build `ee17ef09049f0c67` again, byte for byte;
* its regression and self-tests were run (VALIDATION-5.29.md, section 1).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.28

**Native:** nothing. The engine, the hosts, mwcli, gpustress and eqtime are compiled from the 5.28 source; only the
build identifier embedded in them differs.

**Interface:** `web/lib_deep.js` adds the chart model `pf-5.29-3w-v1` (`EM.DEEP_MODEL29`):
* the 5.18 model with `cfg.first3` (λ in [−3, 3], required): in a three-way pot that sees a flop, the logit of every
  pairwise share of the first seat to act after the flop is lowered by λ;
* it refuses ICM, and `first3` is refused without the model;
* the unknown-model message names the four models;
* at first3 = 0 it is the 5.18 model (P29). pf-5.19-v1, cash-5.20-v1, cash-5.27-sl-v1 and cash-5.28-pt-v1 train to the
  5.28 bytes (B0 (i)).

No library file is added and no page control changes: the 5.18 libraries stay first.

**Tools:**
* new: `tools/pf529.js` (method three-5.29-v1: the flop draw, prep, run, report with P29, C7, F8, H8, S9 and the range
  tables), `tools/pc529.js` (the PC run, resumable), `tools/kit529/run.ps1` (the launcher's PowerShell, Node.js pinned
  by SHA-256, the thread limit of 5.28), `tools/kit529/flops.json` (the 64 flops of the plan),
  `tools/validate_windows529.ps1`;
* `kit523/common.ps1` and `kit525/common.ps1` accept a 5.29 build.

**Tests:**
* new: `tests/v529.test.js` (16 tests);
* the version lists of `v59` to `v519`, `v524` and `v525` add 5.29;
* `v520_win` and the workflow checks name `validate_windows529.ps1`;
* `v519` and `v520_chart` expect the unknown-model message with four models.

`.github/workflows/windows.yml` (release tree) runs `validate_windows529.ps1` and adds `v529` to its test list.

**Version:** `source/VERSION` is 5.29.

**Launchers:**
* `launchers/make_script529.py` writes `validate_windows529.ps1` and `Run 5.11 to 5.29 validation.bat`, which starts
  itself inside the thread limit;
* new: `Run 5.29 three-way check on this PC.bat`.

**Validation (not in the fingerprint):** `validation/5.29/` holds:
* `b0_529.sh`, `release529.py`;
* `pipeline` (the pipeline check of one flop a pot: specs, values, logs, report; no training state);
* `amendment1` (the measurements behind plan amendment 1, their scripts and `summary.txt`; no training state);
* `baseline-5.28.txt`, `baseline-selftests-5.28.txt`, `baseline-regression-5.28.tap.gz` (the 5.28 baseline);
* `windows/three` (the spec and request trained by the validation script);
* `linux-bin/mwcli`, the self-tests, the regression record and the reproducible build.

**Repository:** `.github/workflows/eightmax-5.29-windows.yml` is new.

**Plan amendment 1 in the build:** `tools/pf529.js` solves each flop at 100,000,000 deals with the half at 50,000,000,
with per-deal action streams. `tools/pc529.js` starts its runtime estimate from the 5.26 three-way run on your PC.
`validation/5.29/windows/three/spec.json` carries the per-deal streams. The validation script and packaging train it on
1 and on 2 threads and require the same state.

**An earlier candidate was not released:** build `3d8d94a1851449c1`. Its `v529` still expected a plan without
amendments (1 of 16 failed); only that test changed. Every check was run again on `56cd95a5373d0269`.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 7,165,440 | `ae396042d4dbe070bf71368cd3c0295d2f1b8f31c5b605c7f2d5241d624b7fb2` |
| `mwcli.exe` | 4,821,504 | `9525202a0bf7ecd66c8dfd0451b7ff14bbe7b1cb4c66d3fa7a95fbd3454b338a` |
| `gpustress.exe` | 2,819,584 | `6bf8fb93e1de72149af403f0b0d76fd862b9628594acc691c42b35eb70446c0f` |
| `eqtime.exe` | 2,967,552 | `78efee7badc8d3e1decd3710695d6e8450b4791fc80df6cfbb9a498c109b81b6` |
| `EightMax-Offline.html` | 2,793,727 | `e36ec64b7e073bd028ce922617782613f14558091dce6446ba9c7637154cdb4c` |
| `validation/5.29/linux-bin/mwcli` | 4,100,952 | `2acc58a56dab322a4c1f90ab658ec83089224a1e6bbfd0537c5c202fe3207045` |
| `release-5.29/linux-bin/eightmax` (beside the archive) | 6,266,912 | `a39d99ba353d25e9145d57d60aa5d960ab71b25c2b894320913bfc7e0b304a49` |
| `release-5.29/linux-bin/eqtime` (beside the archive) | 2,193,616 | `1659dd3d2d462bfc877be93eefea153f0f3f0c3df5523074e6657121db78c140` |
| `release-5.29/linux-bin/gpustress` (beside the archive) | 2,020,472 | `9ef7c81507e4fe191b48a91723fb46d84fe4397214e803c6d7312bd92f6f26a6` |

The 5.29 tree was built twice more, in two directories from two copies of the source: **9 of 9 artifacts identical**,
and identical to the development tree's build (`validation/5.29/reproducible-build-5.29.txt`).

## Packaging

`python3 validation/5.29/release529.py <release root> <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>`
follows the pattern of `release528.py`. In step 3 it also checks:
* the shipped page carries `pf-5.29-3w-v1` and no library 5.29;
* every chart library keeps its bytes;
* the shipped `mwcli.exe` trains one three-way flop of the kit, on 1 and on 2 threads to the same state, and gives its
  per-hand values;
* the plan carries amendment 1;
* the kit, its flops, the plan and the pipeline report are in the folder.

`validation/5.28/linux-bin/mwcli` moves into the archive delivered beside the release archive.
