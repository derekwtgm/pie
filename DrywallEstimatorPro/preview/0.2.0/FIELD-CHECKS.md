# Guided room benchmark • Preview C

Run the Release Checks.dll with arguments --field and a folder containing the two PDFs below. The runner verifies the original SHA-256 values before rendering. The public plans are external test inputs. No drawings are included in the distribution.

- bc.pdf from https://www2.gov.bc.ca/assets/gov/farming-natural-resources-and-industry/construction-industry/building-codes-and-standards/guides/bc_std_des_catalogue_v1.pdf
- river.pdf from https://riversideca.gov/cedd/sites/riversideca.gov.cedd/files/adu/1%20Bedroom%20746%20sf-public.pdf

These are horizontal areas in square feet. The B.C. reference uses manually read inside faces of filled vector outlines with rectangular additions and deductions. Page 56 uses the 25 ft outside width. Page 61 uses the 35 ft width. Riverside A1.1 uses the printed 1/4-inch scale and a printed bathroom dimension of 5 ft 2½ in by 8 ft 6 in. Check which framing or finish faces a dimension refers to before overriding a trace.

| Page and area | Reference | Guided | Difference |
|---|---:|---:|---:|
| B.C. 56 bedroom | 181.722 | 181.726 | +0.002% |
| B.C. 56 living and kitchen | 335.510 | 334.863 | −0.193% |
| B.C. 61 east bedroom core only | 106.492 | 106.087 | −0.381% |
| B.C. 61 west bedroom | 171.596 | 171.393 | −0.118% |
| Riverside 9 bathroom | 44.271 | 43.230 | −2.352% |

The old one-click detector declined at the five recorded seeds. Guided tests used approximate manual corners and PDF vector support. The west bedroom doorway needed a sketched boundary. The bathroom used a weak edge. Entering both printed dimensions returned 44.271 sq ft by construction. That result is excluded from detection accuracy.

Checks/FieldChecks.cs records the seeds, formulas, calibration, reverse traversal and checks against regression limits. Limits of 1% for these B.C. examples and 3% for this bathroom are regression checks only. These examples informed development. The reference and the detector share the same source plans. This is a small geometry benchmark, not independent contractor validation of whole-project board, cost or labour quantities.
