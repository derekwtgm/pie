# EightMax 5.23

Successor of 5.22 (build `f238e05a4e03243f`). One new tool and two measurements that run on your PC. The engine, the
interface, eqtime, the desktop host and every format keep their 5.22 source byte for byte; only the build identifier
differs. Existing studies, fixtures, states and checkpoints keep their bytes and their trainer. Cash games and Phase 9:
out of scope (unchanged).

## 1. `mwcli --memory523`: the engine's memory on the app's path

```
mwcli --memory523 spec.json out.json [memory=MiB] [threads=T] [seconds=S] [updates=N] [first=N] [growth=G] [export=1|0] [save=state-file]
```

It does what the desktop application does with a study: create the engine with its table budget, train (in segments,
without exporting), stop at the table limit, the update bound or the time limit, then export the state once. It
reports the operating system's peak of the process after creation, after training and after the export (Windows:
`PeakWorkingSetSize`; Linux: `ru_maxrss`), the table (rows, MiB, whether the limit was reached) and why it stopped.
`save=` writes the exported state.

* **It trains the engine unchanged (G1):** the state it saves is byte for byte the final checkpoint of
  `mwcli --monitor` with the same spec, budget, threads and segments. Checked on Linux for four studies, also against
  the 5.22 `mwcli`; the Windows script checks it again on your PC.
* It refuses what it cannot do (exit 2, nothing written): budgets outside 1 to 65,536 MiB, threads outside 1 to 256,
  `growth` below 1.05, `save=` without the export, unknown options.

## 2. Correction: what `mwcli --monitor` measures

The 5.23 measurement kit (sent before this build, never run on your PC) reported peaks of 4.4 to 9.5 GB as the
engine's. **They were `--monitor`'s own:** at every evaluation it exports the state, parses it into an analysis copy
and keeps the previous copy, so its peak is several times the table budget. That finding is withdrawn. `--monitor` is
unchanged; it is the right tool for convergence and the wrong one for the engine's memory. On the development machine
the engine on the app's path peaks at about 0.85 to 1.2 GB at a 1,024 MiB budget and about 2.1 to 2.3 GB at 2,048 MiB
(information, not a result).

## 3. The two measurements 5.22 left open now ship with the release

The rules were written before any run (`source/tools/kit523/plan-5.23.json`) and are unchanged from the kit, apart from
the instrument (amendment 3: `--memory523` instead of `--monitor`).

* **`Run 5.23 rbes 1024 s comparison.bat`** (about 4 hours, resumable): rbes against the default trainer at 1,024 s on
  rg-turn4 and rg-river3. If rbes is worse on either game, or reaches the table limit where the default does not, the
  next release withdraws the automatic choice of rbes.
* **`Run 5.23 memory measurement.bat`** (at most 2 hours): the peak of both trainers at 1,024, 1,536 and 2,048 MiB on
  the Turn and River examples with eight players. The result sets the cap above which Automatic stops choosing rbes
  (now 1,536 MiB): removed, kept, lowered to 1,024 MiB or lowered to 224 MiB.
* **`Run 5.23 measurement check.bat`** (about 5 minutes): both in their quick form; never a result.

Every script checks that `mwcli.exe` and `eqtime.exe` name the build of `BUILD-INFO.json`.

## 4. Windows validation

`Run 5.11 to 5.23 validation.bat` runs every section of 5.22 plus the section "5.23": `--memory523` saves the four
recorded states, G1 with every logical processor, the measurement check, and (information) the peak on your PC.

## Windows Defender

5.22's `mwcli.exe` was flagged as `Trojan:Win32/Wacatac.C!ml`, a machine-learning detection. A new `mwcli.exe` may be
flagged again. `Allow 5.23 mwcli in Defender.bat`, delivered beside the archive, adds an exclusion for that one file
after checking its SHA-256 against 5.23's, and restores it from quarantine.
