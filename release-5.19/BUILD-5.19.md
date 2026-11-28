# Building EightMax 5.19

Final source/build identifier: `eca9799e980fc6c0` (5.18 was `23205cbc12cae290`).
**New identifier:** `pf-5.19-v1`: the preflop chart model with up to four players in a pot, cold calls and cold
4-bets against a 3-bet, and solved values for listed heads-up pots. It is an option of a JavaScript model and names
the charts made with it (`EM.DEEP_LIB519.model`). The identifiers of 5.10 to 5.18 are unchanged.
Checkpoint format: EMMW4, unchanged. **No native source file changed**; the four programs differ from those of 5.18
because they carry the build identifier and, for `EightMax.exe`, the interface.

Toolchain as in BUILD-5.18.md. The 5.19 tree was built twice in two directories: 9 of 9 artifacts identical
(`validation/5.19/build/reproducible.txt`).

```sh
node source/tools/build.js build
sh source/native/build.sh linux "$PWD/build/native.html" "$PWD/build/linux"
CC=x86_64-w64-mingw32-gcc-posix CXX=x86_64-w64-mingw32-g++-posix sh source/native/build.sh windows "$PWD/build/native.html" "$PWD/build/windows"
node source/tools/verify_build.js .
```

## What changed against 5.18

**Added (6):** `web/lib_deeplib519.js` (the 5.19 charts: 25 and 100 bb, two charts each), `tools/pf519.js` (pot
selection, flop solves, rounds, held-out flops, range tables, the library file), `tools/pf519_identity.js` (the chart
model without the option against the 5.18 source), `tools/pf_ui519.js` (the charts in a browser),
`tools/validate_windows519.ps1`, `tests/v519.test.js`.

**Changed (16):** `VERSION`.
Interface: `web/lib_deep.js` (the option `model`, `maxIn`, `cold`, `solved`; four-way values; `estShare`,
`setSolved`, `dump`, `restore`; nothing on the path without the option), `web/lib_postflop.js` (one function added,
`evalRoot`; the solver is untouched), `web/app.js` (the row "Chart" in the Preflop tab; the note of a four-way
flop), `tools/build.js` (the new library in the page).
Tests: `tests/v59.test.js`, `v510` to `v518` (version lists; the name of the current Windows script);
`.github/workflows/windows.yml`.

**Not changed:** every file under `source/native/`, the trainers, groupings, streams, payoff models, pruning, the
evaluation methods, CUDA, OpenCL, `wasm/`, the 26 fixtures, the push/fold and 15-100 bb libraries of 5.18
(`lib_charts*.js`, `lib_deeplib.js`, `lib_deeplib6.js`), `eqtime`.

**Taken out of the archive (not deleted from the record):** 32 screenshots of the interface tests of 5.9 to 5.18
(27 MiB), now in `EightMax-5.19-screenshots-5.9-to-5.18.zip` beside the release archive; and five copies of
`EightMax-Offline-5.12.html` that were byte-identical to `validation/5.14/ui/EightMax-Offline-5.12.html`. Each
folder has a note with the SHA-256 of what moved. Reason: the release archive must stay under the 100 MiB file limit
of the repository, and 5.18 was at 94.8.

## Artifact fingerprints

| File | Bytes | SHA-256 |
|---|---:|---|
| `EightMax.exe` | 6,557,696 | `b2a1b4e3680148bd3b1120846f58c19a1423874bd52401c9d6ce95461558fc14` |
| `mwcli.exe` | 4,635,648 | `695f21b502c4c041efe210dbb478da60b33e9910dc6ad8abbd2c01e653d442c2` |
| `gpustress.exe` | 2,781,184 | `f43d61eb3629cf0d214fd3e478067ba39d05a9534d47424c9cd8a1e86776ed1a` |
| `eqtime.exe` | 2,867,712 | `0afbd9fc3dc62b44ebd5d0f38553917e16cd6083102dd3bf3dca67618233f2e9` |
| `EightMax-Offline.html` | 2,305,248 | `578a4535803f861bf59bca16c925ce025996b6ef6ba1da177ff40116143f1cb9` |
| `validation/5.19/linux-bin/mwcli` | 3,877,872 | `5745e2e197d134783a026971fc5200e1c9acc3bb374889c6e9815201c25caa43` |
| `source/web/lib_deeplib519.js` | 636,894 | `952903f3bddc2fd2ba9b79d0141f5b4894900ad3d0bc826124261fe1908fd582` |


## Packaging

`validation/5.19/release519.py . <out> --wine --evidence <EightMax-5.12-evidence-2.3-to-5.8.zip>` writes
`EightMax-Windows-5.19.zip` and the identity file, as in 5.18; it also checks that the shipped interface carries the
5.19 chart library.

## Tests and tools

```sh
EM_TEST_MWCLI=$PWD/build/linux/mwcli EM_TEST_HOST=$PWD/build/linux/eightmax node --test --test-concurrency=1 --test-reporter=tap source/tests/*.test.js
node source/tools/pf519.js ...                       # the rounds; RELEASE-5.19.md, section 3
node source/tools/pf519_identity.js <web directory of the 5.18 source>
node source/tools/pf_ui519.js EightMax-Offline.html out.json
bash validation/5.19/run_final519.sh . <5.18 mwcli> <work dir> [web directory of the 5.18 source]
bash validation/5.19/sanitize519.sh . <work dir>
bash validation/5.19/wine519.sh . <wrapper dir> <work dir>
```

Making the charts again: `select`, `round 0`, `round 1`, `round 2`, `average 3 1,2`, `PF519_AVERAGE=1,2 round 4`,
`heldout 4`, `round 1 rules518`, `stats`, `library`, with `PF519_FLOPS=8 PF519_MAXIT=2500`. The flop solver and the
chart model are deterministic; the results in `validation/5.19/charts/` should be reproduced digit for digit by the
same Node.js version. (Rounds 1 and 2 were first solved with a method I abandoned, amendment 1; `fresh` is the
command that solved them again.)
