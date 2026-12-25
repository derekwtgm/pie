# Scan building • Preview D

Calibrate each floor plan, then choose Scan building. Every calibrated page without measurements starts ticked. Untick roofs, reflected ceiling plans, elevations, sections, alternate layouts and second views of a level. Set the typical height and board products and choose Continue. In the next window you can drag a frame around each floor plan: only what is inside is scanned. The outer walls have to be inside. A page without a frame is scanned whole. No room starts selected. Check each one against the drawing, then tick the box beside its area. Review the bathroom boards and the room names, especially where several labels share one outline.

The review explains each outline. A dashed outline labelled "check" is doubtful, and the reason stands under it in the room list. To keep the room, tick that red line and the box beside its area. "Outline from Find room" means that Find room measured the room and two more clicks gave the same area. It can still be marked as doubtful, for example because of a name, an open corner, a part of the scanned outline that is in no outline now, or your frame. The reason stands under it. "Added by Find room" is a place the scan missed: tick it yourself after looking at the plan, because it can also be a balcony, a stair or a detail. A named room that Find room warns about is shown too, as doubtful and with the warning. Some of the room names that are in no outline are listed at the top and marked in brown on the plan. The list is not complete. The button "Select all rooms except red, gold, unticked doubtful and added ones" ticks the rest in one step. Look at every outline all the same.

The scan also works on a page without text. Room names and printed sizes help it: a name can lead it to a room it missed, and the printed size tells a dimension line from a wall.

Use Gaps to check numbered orange spans against the schedule. Enter width, height and sill in feet. A blank height skips that deduction. Only enable mirroring for through-openings. Check the opposite face because nearby parallel walls within 15 inches can match. Each room contributes its own finished face. "Back to page" shows an earlier page again as you left it. At the end choose Save the reviewed pages, the green button. Nothing is saved before that. Esc or Cancel asks first when reviewed pages would be lost. Enter, Esc and the X in that question lose nothing. Scanning a page again replaces its earlier scan and everything you changed in it. Manual traces lock that page against replacement.

The scan favours horizontal and vertical walls and flat ceilings. Outlines from Find room have level and upright sides only. A scanned room with a slanted wall keeps its outline when the two areas are within 15%. Otherwise it can lose the slant, so check rooms with slanted walls. Check alcoves, open rooms, stairs, missing returns, double-height spaces and closets. Correct traces, layers and specifications before quoting. Use guided or manual measurement where needed.

## Reproduce the development benchmark

This older benchmark counts the first step of the scan alone. Since 0.2.3.8 the review shows more and other outlines.

Download the following public drawings into one folder. Run the Release Checks.dll with --scan followed by that folder. The runner checks SHA-256 hashes. See FIELD-CHECKS.md for the other two downloads, river.pdf and bc.pdf.

- set0.pdf from https://riversideca.gov/cedd/sites/riversideca.gov.cedd/files/adu/2%20Bedroom%20800sf-public.pdf
- set1.pdf from https://www.canyonlakeca.gov/vertical/Sites/%7B914485A7-E93B-4BFA-A369-593050FBB784%7D/uploads/APPROVED_ADU_PLAN_TYPE_3_BEDROOM_SAMPLE.pdf
- set2.pdf from https://www.losaltosca.gov/DocumentCenter/View/276/2-Bed-Style-B-Architectural-Drawings-PDF?bidId=

| Sheet (PDF page) | Marked locations | Distinct matches | Extra proposals |
|---|---:|---:|---:|
| Riverside 800 p9 | 5 | 5 | 1 |
| Canyon Lake p10 | 7 | 7 | 0 |
| Los Altos p2 | 6 | 6 | 0 |
| Riverside 746 p9 | 3 | 3 | 0 |
| BC p56 | 3 | 3 | 0 |
| BC p61 | 9 | 9 | 8 |

These plans informed tuning. Point coverage does not measure outline accuracy or prove room completeness. Extra proposals include unmarked spaces. Nine of ten horizontal area comparisons were within 6% of printed dimensions, labelled area or manually traced references. BC p61 west bedroom measured 151.96 vs 171.60 sq ft (−11.45%). Check the alcove manually. Los Altos bedroom 1 picked up a closet label. No independent wall quantity, opening schedule or final bid accuracy is established.

### Development update

The table above is historical. The entry reconciliation pass now yields six unmarked proposals on BC page 61 and 170.045 sq ft for the west bedroom. Verify the closet boundary and manually replace any missing door spans. See Accuracy-Benchmark-Results.csv.

### 0.2.2 geometry

Entry recognition now works at either end of all four walls. The six scans have 39 proposals, including 33 distinct matches and six unmarked shapes. Page 61 has 14 proposals. See Development-Progress-Report.md for the east bedroom core check, full bedroom targets and --irregular Oakville benchmarks. Fine lines and 45-degree recognition are optional. Use the review queue to investigate geometry warnings before export.
