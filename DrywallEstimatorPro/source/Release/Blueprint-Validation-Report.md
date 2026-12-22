# Drywall Estimator Pro 0.2.3.5 / Blueprint validation report

Part 1 is the new test of 0.2.3.5. Part 2 is the 0.2.3.3 report, kept for its OCR, cross-sheet, geometry and speed results, which were not measured again.

## Part 1: 0.2.3.5 on drawings it had never seen

**Summary.**
- Heights printed as text with a value: 57 of 286 found (19.9%). 0.2.3.4 found 36 (12.6%) on the same pages.
- Find room: 36 of 80 rooms within 5% of the area (0.2.3.4: 20). Rooms more than 25% off with no warning: 3 (0.2.3.4: 33).
- Scan building: 19 of 80 within 5%, the same as 0.2.3.4. It did not improve, and it gives no warnings.
- The accuracy targets for walls (80%), ceilings (85%) and area (5%) are still missed.
- All references are Level C: prepared by AI and checked by a second AI pass. No estimator has verified them.

**How it was run.**
- 40 projects (56 PDF files, 1,002 pages), new to this work: 31 from Canada (none from Alberta) and 9 from the US. Some older test files are recorded only by file name, so a repeated project cannot be fully ruled out.
- For each project, the 8 pages with the lowest SHA-256 of the page label were chosen: 276 pages. Earlier tests took 10 pages per file. The rule was changed because some of these projects are split into many one-page files, and it was fixed before the app read any of the drawings.
- AI readers listed 856 height statements without seeing the app or its results. A second AI pass made 18 corrections. 286 of the wall, ceiling and level statements are text in the PDF with a value and make up the main score.
- 81 rooms on 24 plans were measured twice, independently. The 80 that agreed within 5% are used.
- The keys and the code were locked, then both versions were run once. Nothing in the reading or room code was changed afterwards.
- One slip: an AI reviewer of the new code opened the room reference list by mistake before the code was locked and saw one complete room record, from b3-046. Without that drawing, Find room is within 5% on 34 of 76 rooms.

**Heights printed as text with a value.** "Matched" is the share of the app's readings that agree with the key.

| Surface | In the key | Found by 0.2.3.4 | Found by 0.2.3.5 | Matched, 0.2.3.5 |
|---|---|---|---|---|
| Ceilings | 106 | 2 (1.9%) | 11 (10.4%) | 36.7% |
| Walls and plates | 81 | 3 (3.7%) | 4 (4.9%) | 44.4% |
| Levels | 99 | 31 (31.3%) | 42 (42.4%) | 32.1% |
| All | 286 | 36 (12.6%) | 57 (19.9%) | 33.5% |

- Counting everything in the key, with drawn or scanned text and statements with no value: 57 of 707 (8.1%); 0.2.3.4 found 36 (5.1%).
- 12 of the 21 new finds are on one apartment section. Eight of the nine new ceiling finds are there, and they are ceiling elevations, shown as evidence, not room heights.
- 107 of the 113 readings that did not match have a value that is in the key for the same page. Of the other six, two are window heights read as main floor plate heights, which is a real error. The other four are two levels and two storey heights that were not looked into.

**Rooms (80).**

| | Find room 0.2.3.4 | Find room 0.2.3.5 | Scan building 0.2.3.4 | Scan building 0.2.3.5 |
|---|---|---|---|---|
| Rooms with a result | 76 | 75 | 49 | 46 |
| Median area error | 17.8% | 5.6% | 12.3% | 8.8% |
| Within 5% | 20 | 36 | 19 | 19 |
| Within 10% | 30 | 44 | 23 | 23 |
| More than 25% off | 33 | 19 | 19 | 16 |
| More than 25% off, no warning | 33 | 3 | 19 | 16 |

- Find room warned about 36 of its 75 outlines. 14 of the 36 were within 10%.
- When a click is refused, the test tries again up to a few feet away, as a person would. One of the three bad outlines without a warning is such a second click, which landed in a shaft beside the room.
- Rooms were chosen by the AI readers as rooms a drywall contractor would take off. 25 are in single-family homes, 11 in vaulted homes and 9 in townhouses.

**Compared with development.** On the drawings used while making the changes, heights found rose to between 44% and 71%. New drawings gave 19.9%. Expect the lower figure on your own jobs.

Files: Held-Out-Heights-0235.csv, Held-Out-Rooms-0235.csv, and Blueprint-Test-Manifest.json for the source of each drawing.

## Part 2: 0.2.3.3 report (20 December 2026)

This report shows how well 0.2.3.3 reads real drawings it has never seen, compared with 0.2.3.2 on the same pages. It also lists what was not measured.

Every number comes from a run that can be repeated. The files behind it:
- Height-Recognition-Results.csv and Recognition-Comparison-0232-vs-0233.csv: the height counts.
- Dimension-Recognition-Results.csv: every dimension-line reading.
- Cross-Sheet-Validation-Results.csv, OCR-Validation-Results.csv and Complete-Takeoff-Validation.csv: references, OCR and room takeoffs.
- Geometry-Validation-Results.csv: geometry and 3D checks.
- Blueprint-Test-Manifest.json: every drawing set with its public source, SHA-256 and test group.

**Summary.**
- On 32 held-back projects (40 drawing sets, 337 keyed pages):
  - 0.2.3.3 found 29.2% of the heights printed as text with a value; 0.2.3.2 found 20.8% on the same pages.
  - 62.0% of what 0.2.3.3 reports matched the answer key (0.2.3.2: 62.4%).
- Ceiling heights: 12.6% found (0.2.3.2: 2.8%). Wall heights: 8.6% found (0.2.3.2: 1.6%).
- Scanned pages read with OCR: 11.1% of heights found, all by the new correction suggestions.
- On 54 real rooms, Scan building found 33. Its median area error was 2.8%; 20 rooms were within 5%.
- Geometry and regression targets were met. Every recognition, OCR, area and material target was missed.
- **All references are Level C:** prepared and checked by AI. No contractor-verified (A) or professionally verified (B) references exist. No synthetic (D) items are in these scores. Treat every figure as approximate.

## What was tested

- **New collection:** 75 public projects (88 PDF files, 3,611 pages), downloaded from Canadian municipal and tender postings.
  - Origins (projects): BC 61, AB 6, SK/MB 4, other Canada 4. No US sets.
  - The drawings remain their designers' copyright. They were used for local testing only and are not in the repository or the release. The manifest gives each source URL and SHA-256, so the exact file can be fetched and checked.
  - One file was dropped as an exact duplicate of another (same URL and SHA-256).
- **Split:** fixed at 03:29 UTC on 20 December 2026, before any recognizer run on these files.
  - Within each building type, projects are ordered by the SHA-256 of the project name, and the first 35% (rounded up) go to validation. All files of a project stay on the same side.
  - Result: 32 validation projects (43%), 40 files, 1,334 pages. The milestone asked for at least 30%.
- **Building types (validation / development projects):**
  - single-family 4/5, vaulted custom home 3/3, basement development 2/3, townhouse 3/5, apartment 4/6;
  - commercial office 3/4, retail/restaurant 2/3, school/institutional 3/3, hotel 2/3, industrial 3/4, mixed-use 3/4.
  - Two types are one project short of the target: vaulted (6 of 7) and basement (5 of 6).
- **Regression benchmark:** the 20 held-back projects of the 0.2.3.2 collection (377 pages, 1,746 key statements).
- **Recognizer freeze:** the recognizer's 55 source files were hashed at 04:03 UTC, before the validation runs at 04:08 UTC. The hashes still match after all scoring (refs/frozen-0233.sha in the work area). Nothing was tuned on the validation pages after the freeze.

## How the answer key was made, and its limits

- Up to 10 pages per validation file were chosen before scoring (all pages of files with 4 pages or fewer): 337 pages in all.
- Four AI readers worked blind. They had the page images and embedded text but never saw the app's output. They recorded every printed height, level, slope and section dimension, and noted whether each is in the embedded text or only in the picture.
- A separate AI checker went over each reader's pages and issued 38 corrections. All were applied and logged:
  - 36 by the merge tool;
  - 2 by hand where the tool could not match them;
  - 3 more were redone by hand because the tool had applied them to the wrong item;
  - 1 duplicate was removed by hand.
- Result: 1,365 statements, of which 1,212 are ceiling, wall or level heights that count in the scores.
- **This is a Level C reference.** It has not been checked by an estimator or a design professional. Some statements will be wrong, and some heights on the pages will be missing from it.
- Hotel pages (20 keyed) carry no heights in the key. Basement pages (20 keyed) carry one. Mixed-use heights were all in pictures, not text. Those types say little about text recognition.

## How results are counted

- A key statement is **found** when the app reports a height note on the same page with the same value (within 0.05 ft) and a compatible surface.
- **Precision** is the share of the app's readings on keyed pages that match a key statement. Readings that the key lists as not a height (for example a window size) count against precision.
- The main figure is "in embedded text and with a value". Heights that exist only in the picture need OCR and are counted separately.
- Scoring rules and pages are the same as in 0.2.3.2. No drawing was removed and no rule was changed after the results were seen.

## Results: 32 held-back projects (heights in embedded text, with a value)

| Surface | Key | 0.2.3.2 found | 0.2.3.3 found | 0.2.3.3 recall | 0.2.3.3 precision | F1 |
|---|---|---|---|---|---|---|
| Ceiling | 215 | 6 | 27 | 12.6% | 96.4% | 22.2 |
| Wall | 128 | 2 | 11 | 8.6% | 47.8% | 14.6 |
| Level | 469 | 161 | 199 | 42.4% | 60.1% | 49.8 |
| **Overall** | **812** | **169 (20.8%)** | **237 (29.2%)** | **29.2%** | **62.0%** | **39.7** |

- Counting every key statement, including heights only in pictures: 0.2.3.2 found 13.9% and 0.2.3.3 found 19.6%.
- **Lost:** 0.2.3.3 lost none of the statements 0.2.3.2 found.
- **Ceilings:** 21 of the 27 ceiling finds are on one vaulted home (a1-015).
  - The most common miss is tags written with a tolerance, such as "CH: 12'-0"+/-". These are not read. One set (a1-003) prints 31 ceiling heights this way.
- **Walls:** most wall heights are printed as plain section dimensions with no words at either end, so they are not read.

**By building type** (0.2.3.2 → 0.2.3.3 recall):
- apartment 13.0% → 32.2%; school 35.6% → 45.2%; vaulted 7.6% → 17.9%; townhouse 0% → 13.9%;
- single-family 35.6% → 35.6%; industrial 20.3% → 20.3%; office 12.5% → 12.5%; retail 0% → 0%.

**Dimension lines (new in 0.2.3.3):**
- 169 readings on the validation files (0.2.3.2: none). 111 of them are on keyed pages:
  - 79 match a key statement: 49 levels, 21 ceilings, 9 walls;
  - 32 do not (71.2% precision).
- The end words are matched by position, and on busy sections the wrong words can be picked. One example on a1-004: 6'-10 1/2" was paired between floor 60.05' and plate 75.89'.

**False-positive filter (§9):** the same run with the filter switched off gave exactly the same readings, on both the validation and the regression sets. The filter removed nothing, so precision is the same before and after filtering. Readings are still labelled Applicable (63), Contextual (750) or Duplicate (24) in the review list.

## Regression benchmark (20 projects of 0.2.3.2)

- 0.2.3.3 keeps all 171 statements 0.2.3.2 found and adds 19, all from dimension lines.
- Overall found: 9.8% → 10.9% of all key statements. Precision 29.0% → 31.0%.
- Ceiling 59 → 60; wall 4 → 4; level 108 → 126.
- Regression target (100% retained): met.

## Cross-sheet references

These figures come from the validation pages, compared against the sheet numbers and references in the key:
- **Sheet numbers read:** 112 of the 275 keyed pages that print one (40.7%).
- **References found:** 106 of the 181 references printed on keyed pages (58.6%).
- **References that lead somewhere:** of 325 references the app found, 145 (44.6%) point to a sheet that exists in the same set. The rest point to sheets that are not in the posted file, or to sheet numbers the app could not read.

## OCR (32 scanned pages, 72 scorable heights)

| Engine | Found | Recall | Not in key | Precision | Bundled |
|---|---|---|---|---|---|
| Windows OCR, raw text | 0 | 0% | – | – | part of Windows |
| Windows OCR + correction suggestions | 8 | 11.1% | 7 | 53.3% | part of Windows |
| Tesseract 5.3.4 | 2 | 2.8% | 8 | 20.0% | no |
| RapidOCR (PaddleOCR models, ONNX Runtime) | 5 | 6.9% | 2 | 71.4% | no |

- All 8 Windows finds come from "missing foot mark" suggestions on level tags (EL 100-0" → EL 100'-0").
- Suggestions keep the raw text and are never applied by themselves: the user confirms each one. A check proves this, and it was itself shown to fail when the rule was broken.
- OpenCV is not an OCR engine. Pre-processing with it was not tested.
- No other engine was bundled. Windows OCR remains the app's engine.
- Target 75% recall: not met.

## Room takeoffs on real drawings (§17)

- **The test:** 54 rooms on 20 floor plans from the new collection.
  - 30 residential rooms (townhouse, single-family, vaulted, basement) and 24 multifamily or commercial rooms (apartment, retail, hotel, office, school).
  - Each room was measured twice, independently, by AI from the printed dimensions. The reference is the mean of the two.
  - The two measurements agree within 5% (area and perimeter) for 51 rooms. The other 3 are kept in the scores.
- **No professionally verified takeoffs were available**, so none of the 5 asked for are included. These are Level C references.

| Rooms | Scan building (before correction) | After correction (Scan, else Find room) |
|---|---|---|
| All 54 | 33 found; median area error 2.8%; 20 within 5% | 45 with a result; median 8.8%; 20 within 5% |
| 51 where the two references agree | 31 found; median 2.8%; 19 within 5% | 42; median 8.3%; 19 within 5% |

- "After correction" is what a user gets by clicking Find room inside a room that Scan building missed. Find room was 52% off at the median and never within 5%: it stops at furniture, hatching and other ink inside the room.
- Where Scan building merges spaces, the error is large. One 149 sq ft room came out at 1,353 sq ft. Summed over the rooms it found, scanned area is 154% above the reference.
- **Board material:** only 5 rooms have a printed ceiling height, so material can be compared on only 4 rooms. None was within 5% (errors 11.3%, −7.0%, 346.6%, 257.6%). The two large errors are merged spaces.
- Targets (area error ≤ 5%, material error ≤ 5%): not met.

## Geometry and 3D

- 20 geometry rows (Geometry-Validation-Results.csv) all agree with hand calculations within 0.1%:
  - rectangles, L, T and U rooms;
  - sloped and vaulted ceilings;
  - walls with doors and windows;
  - a curved wall.
- The 3D model of the worked example draws 451 sq ft, the same as the estimate.
- Target (geometry ≤ 0.1%): met on the test shapes. These are constructed shapes, not rooms traced off real drawings.

## Target summary

| Target | Result |
|---|---|
| Wall height recall ≥ 80% | 8.6%. Not met |
| Ceiling height recall ≥ 85% | 12.6%. Not met |
| OCR height recall ≥ 75% | 11.1%. Not met |
| F1 ≥ 85% | 39.7. Not met |
| Area error ≤ 5% | median 2.8% where found, but only 20 of 54 rooms within 5%. Not met |
| Material error ≤ 5% | 0 of 4 rooms. Not met |
| Geometry ≤ 0.1% | 20 of 20 test shapes. Met |
| Regression 100% | 1,227 of 1,227 checks; 0 benchmark statements lost. Met |

## What this means for you

Auto heights finds more than 0.2.3.2 did, mostly level markers and dimension lines. It still leaves most ceiling and wall heights Missing on new drawing sets.

Scan building measures rooms well when it finds them on its own. Check every room it finds against the plan: merged rooms are the big errors. Do not rely on Find room for an accurate area.

Check every proposed height and every room against the drawing before quoting. Use the readiness check before any customer export.
