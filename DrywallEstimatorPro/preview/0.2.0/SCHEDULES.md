# Preview E • Schedule reading

Scan building searches all sheets for embedded text. Check page numbers beside schedule sizes and specification notes. In the floor review, adjust each room's wall height in feet. Select Gaps and choose the matching door or window tag under the fields. Choices are ordered by width. Check the tag, width, offset and height on the plan. Enter the window sill explicitly. Clear the height to omit a deduction. Check unmatched openings manually.

The reader uses positioned PDF text, a schedule heading and imperial dimensions. It supports lettered windows and numbered doors with door type text. Rotation, uncommon fonts, missing tags, fractional sizes, image-only pages and different column orders can defeat recognition. Whole inches followed by a proper fraction in halves, quarters or eighths are supported. Verify every size against the original. Notes are keyword excerpts, capped at 12 per page. Neither notes nor width ranking prove which assembly or opening applies. Mark selection fills editable dimensions only. Recheck openings after changing heights. No deductions are created from the schedule alone.

## Field checks

Run Release Checks.dll with --schedules and the folder containing these PDF names. Checks verify SHA-256 and compare page, opening kind, tag, width and height. Independent reference rows came from Poppler layout text, including a manually checked fractional width. The PDFium reader produced 77 proposed entries and matched all 71 reference rows. The six other proposals were outside the reference checks. The layouts are related and were used during development. This test does not validate every opening instance, sill or estimate.

| PDF | Plan | Pages | Proposed | Reference matches |
|---|---|---:|---:|---:|
| add0.pdf | Moreno Valley plan 3 | 17 | 16 | 14 |
| add1.pdf | Moreno Valley plan 6 | 17 | 11 | 11 |
| add2.pdf | Salinas 2B | 33 | 16 | 15 |
| add3.pdf | Riverside 1200 | 33 | 17 | 15 |
| add4.pdf | Salinas 2A | 33 | 17 | 16 |

- [add0.pdf](https://www.moval.org/adu/pdf/plans/1-bedroom-Plan3-SitePlan-T24.pdf)
- [add1.pdf](https://www.moval.org/adu/pdf/plans/2-Bedroom-Plan6-T24.pdf)
- [add2.pdf](https://www.salinas.gov/files/sharedassets/city/v/1/community-development/housing-documents/plan-set-2b-for-public-distribution.pdf)
- [add3.pdf](https://riversideca.gov/cedd/sites/riversideca.gov.cedd/files/adu/3%20Bedroom%201200sf-public.pdf)
- [add4.pdf](https://www.salinas.gov/files/sharedassets/city/v/1/community-development/housing-documents/plan-set-2a-for-public-distribution.pdf)
