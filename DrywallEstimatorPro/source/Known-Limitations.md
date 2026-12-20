## 0.2.3.1 automatic heights

- Auto heights reads vector text only. Scanned pages and outlined text are not read. Heights printed without a recognised label are not read either, even when they are text: bare numbers on section and elevation dimension strings, and level or elevation tags whose label or unit is not recognised (LEVEL 1 85000, T/O SLAB 100.000, MAIN FLOOR LEVEL 49.50').
- A note is tied to a trace only when the note sits inside that room's outline on the same page, carries the same room name on the same storey, or is a "typical" note on the same page. Notes on a different sheet are matched only by room name. Grid lines, callout bubbles and detail references are not followed.
- "High confidence" means two or more different sheets agree. It does not prove the height is right for the whole room, for every face or for every revision. Always review before quoting.
- Bare numbers with two or three decimals (for example 3.050) are treated as metres. On level, floor, plate, top-of-wall and structure notes they are flagged "m assumed" and shown as context only. On ceiling and wall notes they are not read at all. None of these, nor EL elevations, geodetic or level datums, ever become wall or ceiling heights. Auto heights does not subtract a floor elevation from a structure or top-of-wall elevation. In Height review you can select one top-of-wall note and one floor note to calculate the difference yourself.
- A note joins the smallest traced outline around it. If only an outer perimeter is traced, every note inside it is compared, and disagreements become Conflicts.
- Plan titles give a page its storey. Pages without a recognised plan title (for example sections and schedules) give none, so room-name notes there match only on their own page.
- Plate, top of wall (without AFF) and structure notes can only give a Low confidence wall height, and only for values from 3 to 40 ft written in feet-inches or with a printed unit. A top-of-wall note marked AFF is used directly. Bulkheads, acoustic ceilings, open-to-below and vault notes produce warnings, not heights.
- The resolver never fills in a height that the drawings do not state. Traces with no evidence keep their current height and are marked Missing only if they have no recorded source.
- Conflicts are not applied. Locked and sloped-profile traces are never changed by Auto heights.
- The gable tool needs a rectangular vault outline with equal eaves. Hips, dormers, unequal eaves and clipped gables must be drawn by hand.
- The 3D preview is a simple isometric sketch for checking. It does not show openings, layers or finishes, and you cannot edit in it.
- The high-work allowance is off until you enter both a rate and a height. No rate is supplied. It is charged per sq ft of finished surface, not per board layer. It applies to the whole net face (after openings) of a wall whose highest point is above the height, and to the whole ceiling above it, not just the part above that height. A sloped ceiling's ridge is not stored, so sloped ceilings with the eave below the height, and ceilings with no level, are counted as "not checked" for you to add by hand.
- Scan building refuses to save over pages that hold locked heights.
- On nine Canadian drawing files held back for testing, Auto heights found 44 of 564 printed height statements (7.8%): 10% of ceiling notes, 9% of level markers and 2% of wall, plate and structure notes. On the drawings used during development it found 44%. Expect most heights on a new drawing set to be Missing and entered by hand. See Blueprint-Validation-Report.pdf and Height-Recognition-Results.csv.
- Ceiling tags that give a ceiling type and a metric height (ACT-1 2800, GWB-1 2800, SWC-1 3200) are not read. In the held-back test they made up 77 of the 81 ceiling heights printed with a value in one office set. The rest were dimension strings, which are not read either.
- The storey line of a unit or room label (SECOND FLOOR, THIRD FLOOR) next to a door size (6'-8", 2'-6") or another value can be misread as a floor level. Level markers are never used as heights, so no quantity changes, but these readings clutter the evidence list.
- Inch fractions printed as small raised text can be dropped (19'-1 1/2" read as 19'-1"). Check plate heights against the drawing.

## 0.2.3 height preview

- Contractors select applicable notes and verify scope, revisions, datum and finish. No automatic building or room matching, callout resolution, scan OCR integration into Heights, complete RCP segmentation or guaranteed conflict detection. Page type is a keyword hint. Confidence describes selected text agreement only.
- Ceiling level is descriptive. Enter pitch separately. Vault splitting requires a precise rectangle and equal eave heights. Check moved edges, discontinuities, ridge lines and slopes manually. Planes and soffit sides become independent traces. No linked editing, automatic holes, 3D display or automatic gable creation.
- Use a single profile for both faces. Split opposing finishes into distinct face paths where required. Openings need positions and conservative rectangular clearance. Layout and seam allowances use segment peak heights. Inspect them manually. No automatic access premiums.
- Source notes can be replaced by explicit edits. No hard lock or persistent conflict register. A review flag does not certify completeness. Keep a backup and avoid opening these projects in older builds.


# Development build limitations

## 0.2.2 geometry

- Fine lines and 45° detection are optional on the selected pages. Light fixtures, drawing borders, hatching and title blocks can appear as rooms. Door gaps can break angled walls. Entry repair looks for a single rectangular recess next to a return. If two repairs compete, measure manually. Check the shape and all openings after any repair.
- A guided fit follows visible ink and may choose the wrong wall face. Shift-click Guide room for shallow angles. Use Wall and Ceiling for manual correction. Corners and slopes on paired traces remain independently editable.
- Scan review checks same-page footprints with at least 0.01 sq ft of overlap and the same selected scope. Saved project checks are advisory. They do not detect duplicate views across pages, every omitted partition, arc overlaps or all near-parallel strokes. Recheck shafts, stairs, voids and stacked ceilings separately.
- Curved wall measures one face of a constant-radius arc. Measure the other face separately. Follow the curve for opening widths and offsets. Automated opening projection does not apply to arcs. Layout estimates developed length only. Verify material suitability, allowable bend radius and joints manually. Curved ceiling outlines and variable-radius walls need separate measurements.
- Use 0.2.2 or later with curved projects. Older versions may use the shorter straight distance between endpoints. Keep a backup.

All takeoffs need drawing review. No project-level accuracy target is established.

- Missing vector text, outlined digits, rotation or unusual schedules can leave doors untagged. Pocket, bifold, sliding, double, garage and full-height openings and archways need manual confirmation. Swing evidence is experimental. Window projections can mistake grid bubbles for tags. Sill inference requires a recognized head-height table. Confirm elevations and all opening styles. Round heads assume a semicircle. Full-height openings omit the head return.
- Inventory groups matching tags on confirmed opposing geometry. Face counts can exceed physical counts. Fragmented walls and adjacent repeated tags can still cause duplicate or missed findings. Mirroring assumes aligned opposing segments. Confirm return depths only once, including across separately edited faces. Gap review can skip unknowns. Recheck before quoting.
- The new manifest inventories source files and byte revisions. Null revisions mean no verified drawing revision. S1/S2 are filename submission identifiers. Modification dates are document metadata. Planning drawings and addenda do not demonstrate complete construction scope. Municipal links may expire. Do not redistribute source drawings.
- Category targets remain open, particularly basement developments, industrial, hospitality, commercial office, retail and restaurant. No verified Alberta addition. One reserved rotated residential page has tagged-opening references only. Six reserved files remain unscored.
- Windows-hosted smoke tests do not exercise interactive editing or confirm performance on the specified Windows 11 GPU hardware. Unsigned preview. Contracts require qualified review.
