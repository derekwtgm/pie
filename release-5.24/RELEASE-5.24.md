# EightMax 5.24

Successor of 5.23 (build `c456acab1e2a9979`). It applies the two decisions of the 5.23 measurements on your PC
(release-5.23/RESULTS-YOUR-PC-5.23.md) and ships a Defender allow tool. The engine, eqtime, the desktop host and every
format keep their 5.23 source byte for byte; only the build identifier differs. Existing studies, fixtures, states and
checkpoints keep their bytes and their trainer. Cash games and Phase 9: out of scope (unchanged).

## 1. Automatic may choose rbes up to 2,048 MiB

5.22 and 5.23 chose rbes automatically only up to a strategy budget of 1,536 MiB. Measurement B of 5.23 on your PC
found the rule written before the run (plan-5.23.json: M1a, rbes at most 300 MiB above the default; M1b, every peak at
most 8,192 MiB; every run at the table limit) holding at 1,024, 1,536 and 2,048 MiB. The largest excess was +45 MiB and
the largest peak 2,248 MiB. By that rule the cap is removed: `EM.RBES_AUTO_MAX_BUDGET_MIB` is now 2,048, the largest
budget of the form. The form's budget stops at 2,048 MiB; above it Automatic keeps
the default trainer and says why: nothing was measured there.

* **What changes:** a new Multiway study with Trainer "Automatic" at more than 1,536 and at most 2,048 MiB, where every
  other condition of rbes holds, now trains with rbes. In the test matrix that is 4 of the cases compared against
  5.23 (every other case chooses exactly as 5.23 did).
* **What does not change:** the spec the engine receives contains no budget, so the 2,048 MiB rbes study sends the
  5.23 rbes spec byte for byte; the trainer itself is unchanged. A saved study keeps the trainer it stored (a 5.23
  study at 2,048 MiB keeps the default trainer). "Default trainer" and "rbes" in the Trainer setting override
  Automatic as before.

## 2. The automatic choice of rbes stays

Measurement A of 5.23 (rbes against the default trainer at 1,024 s on rg-turn4 and rg-river3) did not trigger the rule
W1024: rbes was worse on neither game (ratios 0.942 and 0.770, both intervals include 1, so "unresolved", not "better")
and never reached the table limit where the default did not. Nothing changes.

## 3. "Allow EightMax programs in Defender.bat"

Defender quarantined 5.22's `mwcli.exe` and 5.23's `eqtime.exe` on your PC (machine-learning detections of unsigned
programs, `Trojan:Win32/Wacatac.C!ml`). The launcher runs `source\tools\allow_defender524.ps1` as administrator. For
each of `EightMax.exe`, `mwcli.exe`, `eqtime.exe` and `gpustress.exe` of the EightMax folder, and nothing else, it
adds one exclusion, restores the file from quarantine if it is missing, and compares its SHA-256 with
`SHA256SUMS.txt`. A file that does not match loses its exclusion and must not be run. No checksum is written into the
script. `-CheckOnly` changes nothing in Defender; the validation script runs it.

## 4. Windows validation

`Run 5.11 to 5.24 validation.bat` runs every section of 5.23 plus the section "5.24": the page holds the 5.24 rule;
the Automatic study at 2,048 MiB trains with rbes to the state recorded on Linux with one thread and with every logical
processor; and `allow_defender524.ps1 -CheckOnly` finds 4 of 4 programs equal to `SHA256SUMS.txt`. The 5.23
measurement launchers still ship and accept a 5.24 build; no new measurement is needed.
