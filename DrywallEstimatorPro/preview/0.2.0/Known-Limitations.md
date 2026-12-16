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
