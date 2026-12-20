## 0.2.3.1 development preview • 19 December 2026

- Auto heights: reads every page in the background (with progress and cancel), proposes a wall height or ceiling level for each measurement, shows the reason and every source note, and applies only the rows you keep ticked. One Undo reverses it.
- Recognition reads many more printed forms: value-first notes (9'-0" CLG), room tags with sizes, CLG @, plate heights, underside of structure and joists, bulkheads, soffits, dropped and suspended ceilings, slopes in x:12, x/12, x IN 12 and degrees, vault and open-to-below notes, level markers with metric or imperial elevations, typical notes (TYP, U.N.O.), Unicode fractions and quote marks. Labels and values printed as separate pieces are joined by position. Overprinted duplicates are removed.
- Notes are matched to measurements by position inside the room, by room name on the same storey, or as a typical note on the same page. Statuses: Confirmed, High, Medium, Low, Conflict, Missing. Conflicts and missing heights are recorded on the measurement and never filled in. Acoustic ceilings never set a wall height.
- Lock a confirmed height in Heights. Locked heights are never changed automatically.
- Vault / soffit adds triangular gable faces above the eave.
- Colour-coded height labels, height status in the review queue (conflicts and missing first), and a simple 3D preview of the current page.
- Optional high work allowance per sq ft above a chosen height, blank by default.
- An independent code review of the first draft reported 32 findings; 31 were confirmed, two pairs were the same problem, leaving 29 distinct problems. All were addressed before release. 17 of the 19 reading, matching and costing fixes have a check that fails on the draft code; of the other two, the allowance unit was a screen label change with no check, and ceilings with no level have a check on the released code only; 10 screen, packaging and Scan building fixes were checked by reading the code only. One is partial: sloped ceilings below the allowance height are counted as "not checked" rather than measured. Fixes include: elevations (EL) and unit-guessed values are never proposed as heights, "1'-6\" TO WALL" clearances and code minimums are ignored, CLG (ACT) is acoustic, roof pitches never slope a ceiling, stacked tags pair correctly, bulkhead sides and vault planes are never overwritten, a note counts for the smallest room around it, acoustic rooms never give walls a ceiling height, hand-entered and 0.2.3 heights start unticked, Scan building will not overwrite locked heights, and gable faces count for the high work allowance from their eave.
- More printed forms: C.H.7'7" room tags with sizes, several notes on one line, floor-to-ceiling height, 8'-6" CLEAR, pony and foundation walls, RL and FL levels, voids, SLOPE CEILING, U/S BEAMS.
- Tested on real drawings: 29 GitHub PDF files with answer keys and 35 Canadian municipal and tender PDF files. On nine Canadian files held back for testing, Auto heights found 44 of 564 printed heights, levels and related notes (7.8%), against 44% on development drawings. See Blueprint-Validation-Report.pdf.
- Checks: 564 local checks, up from 391, including a database written by the 0.2.3 build that must open with identical quantities.

## 0.2.3 development preview

Added contractor-selected height evidence, linear wall profiles, vertex labels, vault splitting and soffit sides. Updated opening clearance, layout and review. Added 116 checks and 35 field PDFs to the manifest. Read Known-Limitations.md before use.

# Drywall Estimator Pro

## 0.2.2 • 15 December 2026

- Scan building now checks for recessed entries on all four walls and either end. Gold outlines identify reconstructed entries. Verify their doorways and returns.
- Try the optional fine-line and 45-degree passes for thin walls and bay windows. Guide room handles nonrectangular sketches. Shift-click the button to keep shallow angles.
- Select Curved wall to measure a circular face with three clicks. The wall length, deductions, material area and layout use arc length.
- Check overlaps before accepting rooms. Review queue identifies overlapping ceilings, repeated straight runs, nearly closed paths and scanned wall/ceiling pairs that no longer align. PDF export warns if issues remain.
- Added 74 local regression checks and two Oakville field cases. The development report explains the expanded B.C. bedroom reference.
- Back up first. Older builds can treat a curve as a straight wall and lose its bend on save.

## 0.2.1 • 15 December 2026

- Added an opening inventory and drawing navigation for accepted scans. Shared walls can have two measured faces for one physical opening. Verify the listed spans before deducting them.
- Read combined imperial size cells and retry rotated schedule rows. Show inferred sills and optional rows when the table provides supporting evidence.
- Added swing and panel evidence, editable round heads, full-height returns and checks for unresolved partitions.
- Added two marked regression drawings and one reserved evaluation. See Opening-Benchmark.csv for misses and extra proposals. Recognition still requires manual review.

## 0.2.1-dev.1 • 15 December 2026

Development snapshot on top of 0.2.0 Preview E. All automatic suggestions need review. Back up existing projects before opening this unsigned preview. New fields default to no added return, no pitch and no reviewed status. Older builds do not understand the new fields. Avoid saving a new project with an older build.

- Connect schedule tags to wall gaps, detect possible swing arcs and project exterior window marks. Add return depths and deduction thresholds.
- Reconcile some closet entries and measure shared angled walls by projection.
- Index page types, scales, heights and board specifications. Add searchable evidence, assembly references and ceiling pitch.
- Compare sheet options by cost, waste or installed cost. Export supply allowances. Compare finishing levels and crew operations separately from quote pricing.
- Locate a trace from the review queue and control overlay visibility. Undo and redo saved edits in the open drawing.
- Itemize additional trades and costs. Expand draft document choices.
- Add a 42-file source inventory, 9 reserved cases, automatic area comparisons and field checks. See the validation report for coverage limits.
