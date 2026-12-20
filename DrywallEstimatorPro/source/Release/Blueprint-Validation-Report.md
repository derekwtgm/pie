# 0.2.3.2 / Blueprint validation report

This report shows how well 0.2.3.2 reads heights printed on real drawings it has never seen, and compares it with 0.2.3.1 on the same pages. It also lists what was not measured.

Every number comes from a run that can be repeated. The files behind the report:
- Height-Recognition-Results.csv: the counts.
- Blueprint-Test-Manifest.json: every drawing set with its public source, SHA-256, test group and redistribution note.
- Cross-Sheet-Validation-Results.csv and OCR-Validation-Results.csv: the cross-sheet and OCR figures.

**Summary.**
- On 20 held-back drawing sets (359 pages):
  - 0.2.3.2 found 15.6% of the heights printed as text with a value; 0.2.3.1 found 9.9%.
  - About a third of what 0.2.3.2 reports matched the answer key, against about half for 0.2.3.1.
- The recognition and precision targets were missed. Area error and cross-sheet were not measured on real drawings. The regression target was met (825 of 825 checks).
- Treat these figures as approximate: the answer key was prepared and checked by AI and has not been verified by an estimator.

## What was tested

**Drawing sets.** 56 public drawing files from 55 projects (1,303 pages) were collected for 0.2.3.2, Canadian first:
- mostly British Columbia municipal and tender packages (40 of 55 projects);
- 2 from Manitoba, and 1 each from Alberta, Saskatchewan, Prince Edward Island and Quebec;
- 9 US sets, used to fill categories (3 of them in the validation group).

They cover single-family houses, basement developments, vaulted custom homes, townhouses, apartments, mixed-use, offices, retail and restaurants, industrial buildings, and schools and other institutional buildings.

The drawings belong to their owners and are not stored in the public repository. The manifest gives each file's public address and SHA-256 so it can be fetched and checked.

**Test groups, fixed before any run.** The split rule is recorded in the manifest. Before the recognizer read any new file, projects were split by category:
- 21 projects (377 pages, 38% of projects) went to an independent validation group;
- the rest went to development.

All files of one project stay in the same group.

Nine earlier held-back files from 0.2.3.1 had been looked at during 0.2.3.2 work. They were moved to development and replaced by new validation projects.

**Freeze.** The recognizer was frozen before the validation group was read, at commit 1fdd654, with the SHA-256 of each built program file recorded. The validation run used exactly that build. 0.2.3.1 was then run on the same files for comparison.

**After scoring, one project was moved out.** Scoring showed a real defect on one project (s1-007): a bare elevation such as "Top Plate EL 230.59" on an imperial set was shown as metres (756.5 ft). The defect was fixed after scoring, so that project no longer counts as independent. It moved to development and is reported separately.

The independent result below uses the remaining 20 projects (359 pages, 36% of projects). No other change was made after scoring. No test selection, scoring rule or confidence threshold was changed to improve a figure.

## How the answer key was made, and its limits

- Four AI readers went through every page of the 21 validation projects. They worked blind to the software's output, reading rendered page images and the PDF text.
- They wrote down every printed wall height, ceiling height, level marker, floor elevation, slope, bulkhead and related note, with its value in feet.
- A second, independent AI pass re-read each batch, hunting for misses, wrong values and legend samples. Its 30 corrections were applied: 26 automatically and 4 by hand.
- The key has 1,979 statements on 377 pages.

**This key is AI-prepared, not estimator-verified.** It can contain mistakes. Some differences between key and software are conventions rather than errors:
- the key sometimes records a level as 0 relative to the ground floor where the drawing also prints a geodetic value;
- the key lists a note once even when the drawing prints it four times.

The report therefore shows precision two ways.

## How results are counted

- **Found:** the software produced a reading of the same kind, on the same page, with the same value as a key statement. Values must agree within 0.01 ft, or within 0.05% for large elevations. Each reading can match only one statement.
- **Recall:** found ÷ key statements.
- **Precision:** found ÷ all software readings on keyed pages.
- **F1:** combines the two.

The main figures use key statements that are in the PDF's text layer and carry a value. Statements drawn as outlines, scanned, or without a value (such as "height to suit") are shown separately in the CSV.

These rules are the same as for 0.2.3.1, with one addition: the "with a value" scope. Both versions are scored by the same rules.

## Results: 20 independent projects (359 pages)

| Category | Key | 0.2.3.1 found | 0.2.3.2 found | 0.2.3.1 recall | 0.2.3.2 recall | Target |
|---|---|---|---|---|---|---|
| Ceiling heights | 171 | 54 | 54 | 31.6% | 31.6% | 85% |
| Wall, plate, structure | 113 | 0 | 1 | 0.0% | 0.9% | 80% |
| Levels and elevations | 477 | 21 | 64 | 4.4% | 13.4% | 85% |
| Overall | 761 | 75 | 119 | 9.9% | 15.6% | 80% |
| Every key statement (incl. outlined, scanned, no value) | 1,546 | 75 | 119 | 4.9% | 7.7% | |

| Precision | 0.2.3.1 | 0.2.3.2 | Target |
|---|---|---|---|
| Readings matched / all readings | 75 / 136 = 55.1% | 119 / 368 = 32.3% | 95% |
| Same, with repeats of a matched value set aside | 61.0% | 42.0% | |
| Ceiling readings only | 84.4% | 84.4% | |
| F1 overall | 16.7% | 21.1% | |

Most of the 0.2.3.2 gain is level markers and floor elevations (metric markers, legends, compatible elevations). Ceiling recall did not change on this set. The new metric ceiling-tag reading needs a legend in the same set, and these projects had few.

Wall heights stay almost unread: on these drawings they are mostly bare dimension strings on sections.

Precision fell because 0.2.3.2 reads more level markers and site spot elevations, and repeats of each. These readings are evidence only. A level marker or elevation never becomes a wall or ceiling height by itself.

**By building type (0.2.3.2, found / key):**
- basement development 35/101;
- single-family 40/179;
- school and institutional 9/119;
- townhouse 16/122;
- retail and restaurant 15/40;
- vaulted custom home 4/14;
- apartment 0/44;
- commercial office 0/104;
- mixed-use 0/37;
- industrial 0/1.

The zero rows are sets whose heights are printed as bare spot values (54', 10'-3" T.O.S.) or level tags in forms the recognizer does not read.

**Including the moved project (21 projects, as first reserved):**
- 0.2.3.2 frozen: 168 of 960 (17.5%), precision 28.5%;
- 0.2.3.1: 80 of 960 (8.3%), precision 23.4%.

On s1-007 alone, the fixed release build finds 52 of 199 (26.1%), against 49 for the frozen build. That project is now development data, so this is not an independent result.

## Results on development drawings (used for tuning)

On the 9 keyed development sets used while building 0.2.3.2:
- 0.2.3.2 found 171 of 511 (33.5%), precision 48.6%;
- 0.2.3.1 found 43 (8.4%).

These pages were studied while the code was written. The gap between 33.5% and the independent 15.6% shows how much of the improvement does not carry over to new drawings.

## Cross-sheet

The section 16 cross-sheet target (90%) needs the software to report which sheet's note applies to which room on another sheet. The program does not output those links in a form that can be scored, so the target is **not measured**.

As a stand-in, Cross-Sheet-Validation-Results.csv counts values printed on two or more pages of one project and checks whether the software found them on every page:
- 0.2.3.2: 16 of 126 (12.7%);
- 0.2.3.1: 9 of 126 (7.1%).

## OCR

- **Synthetic sheet:** real Windows OCR, followed by the same note reader Auto heights uses, read a ceiling note (CLG HT 9'-0") as a 9 ft ceiling at the right position on a 9,000-pixel-wide test sheet on the Windows build machine. 27 Linux checks cover OCR output parsing, cleaning, tiling, the Low cap and the rule that OCR never counts as independent confirmation.
- **Real pages:** two held-back sets were downloaded on the Windows build machine during the test (checked by SHA-256, not stored) and read with Windows OCR on every listed page:
  - s1-024, a scanned Winnipeg set for two infill houses with basement suites, pages 12 to 28;
  - s3-035, a retail package with outlined text, pages 1 to 15.
- OCR returned 6,036 lines from 32 pages in 55 seconds. The key has 100 heights and 3 roof slopes with a value on those pages. **The recognizer produced no height or slope from the OCR text** (0 of 103).
- The text shows why:
  - feet and inch marks were lost or swapped (EL. 124-0' for EL. 124'-0", @ 0-0' A.F.F.);
  - slashes became letters (TIO ROOF, IJ/S OF TRUSS);
  - labels and values came back as separate lines.
- **Routing:** in normal use only 4 of these 32 pages would even be sent to OCR. The scanned house pages carry a text layer from the scanner, and Auto heights only uses OCR on pages with no text at all.
- The OCR code was not changed after this measurement, so that these drawings stay independent. OCR-Validation-Results.csv lists every page.

## Geometry, area and the worked example

- Geometry-Validation-Results.csv (13 rows) and Complete-Takeoff-Validation.csv (8 rows) are produced by the program from fixed synthetic cases and pass. They include:
  - the worked example (451 sq ft installed, 16 sheets, $383.35);
  - a real 0.2.0 project database that must upgrade and reopen with the same quantities.
- **Area error on real drawings (target ≤5%) was not measured.** That needs hand takeoffs of real projects by an estimator, which were not available.

## Regression and Windows

- 825 local checks pass on Linux (564 in 0.2.3.1). Regression-Test-Results.txt has the list.
- The 0.2.3.2 fixes listed in the progress report were each broken on purpose, and at least one check failed every time. The new metric-tag, dimension-string and fraction reading was not tested this way.
- The same checks, a smoke test of the desktop app, installer and uninstaller, and real Windows OCR ran on a GitHub Windows Server build machine (Windows-Validation-Results.txt).
- Nothing was run on a Windows 11 PC with the contractor's hardware.

## Target summary

| Target | Result |
|---|---|
| Wall recall ≥ 80% | 0.9%. Not met |
| Ceiling recall ≥ 85% | 31.6%. Not met |
| Elevation recall ≥ 85% | 13.4%. Not met |
| Overall recall ≥ 80% | 15.6%. Not met |
| Precision ≥ 95% | 32.3% (42.0% with repeats set aside). Not met |
| Cross-sheet ≥ 90% | Not measured (stand-in 12.7%) |
| Area error ≤ 5% | Not measured on real drawings |
| Regression 100% | 825 of 825 local checks pass |
| Contradictory slopes applied: 0 | Enforced by regression checks; not measured on real drawings |

## What this means for you

Auto heights saves typing where a drawing prints clear text notes. On most new drawing sets it will still leave most heights Missing, especially:
- wall heights;
- offices, apartments and other sets that print heights as bare dimensions.

Check every proposed height against the drawing before quoting. Use the readiness check before any customer export.
