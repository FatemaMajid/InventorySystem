# InventorySystem cleanup progress

Last reviewed: 2026-12-27. Working branch: `feature/inventory-enhancements`.
Production and `main` are outside this workflow. Do not alter the shared SQL schema or current UI without a justified, reviewed requirement. `feature/financial-analysis` is a quality reference, not an automatic source of code.

## Engineering contract

Apply Clean Code, SOLID, DRY, KISS and YAGNI; feature-based modular structure; separation of responsibilities; OWASP-aware validation and authorization; strong typing; explicit error handling; maintainable naming; meaningful tests. Preserve existing behavior, API contracts, exports and SQL schema unless a change is justified. Prioritize security, correctness, maintainability, readability, performance, then scalability. Never report tests as passed unless they were run.

For each batch: inspect the current code and tracked/untracked state; write down the problem and smallest safe change; review security and regressions; run applicable checks; record actual results; commit only reviewed paths; push without force; verify local HEAD equals origin. Keep local backup/report files untouched until explicitly reviewed.

## Roadmap

| Stage | Scope | Status |
| --- | --- | --- |
| 01 Baseline | Verify branch, commits, local changes and backup files | Current checkpoint verified; full history of the three copies still needs reconciliation |
| 02 Architecture audit | Map backend, frontend, contracts, duplicated files, authorization and dependencies | In progress; no claim of complete audit |
| 03 Item status | Review item classification, analysis, exports and financial calculations against accepted behavior | Existing work present; final cross-branch regression pending |
| 04 Cleanup | Code, files, localization, duplicate logic and focused security fixes | In progress; current execution track is Stage 03H below |
| 05 Integration | Compare feature branches and resolve conflicts with reviewed changes | Not started |
| 06 Regression and merge readiness | Run checks, test critical workflows and review merge result | Not started; no merge approved |

Stage counts are fixed at six for this roadmap. Batch counts within an open stage are not fixed until its audit is complete; do not present an invented percentage.

## Stage 03H checkpoint

The following commits are reported as pushed and verified against `origin/feature/inventory-enhancements`. These checks describe only the cited batch, not an end-to-end acceptance of the entire application.

| Batch | Commit | Change | Verified evidence / limit |
| --- | --- | --- | --- |
| 01 | `8c7713a` | Legacy preview accepts `.xlsx` only | .NET build passed with three nullable warnings; no endpoint runtime test |
| 02 | `508bd67` | Correct AR/EN upload extension labels | Frontend lint and build passed |
| 03 | `829d571` | Remove unused duplicate session service | Reference search and frontend lint/build passed; backup retained |
| 04 | `d5ee68a` | Align client 20 MiB upload limit and translations | Frontend lint/build passed; Arabic oversized-file UI observed |
| 05 | `7a5eacf` | Clear previous upload on invalid replacement | Frontend lint/build and manual UI observation |
| 06 | `88be1fd` | Ignore stale preview responses | Frontend lint/build passed; network race not browser-tested |
| 07 | `24ebf0e` | Preview race regression script | Three Node tests passed; frontend lint/build passed |
| 08 | `446c382` | Localize current API Excel upload errors | .NET build passed; no direct AR/EN endpoint test |
| 09 | `b5fb76e` | Localize legacy import responses | .NET build passed with three pre-existing nullable warnings; no direct endpoint test |
| 10 | `f4bab87` | Handle nullable export labels and missing chart content root | .NET build passed without warnings; no runtime export test |
| 11 | `00fb2e3` | Add upload validation regression cases for invalid replacement and the 20 MiB boundary | Six Node tests, frontend lint and build passed locally; no browser interaction test |
| 12 | `8aaf93c` | Return localized invalid-file error for failed confirmation row validation; remove dead comments | .NET build passed without warnings; HTTP response not directly tested |
| 13 | `b9a3b6b` | Reject null row lists or null row elements in the legacy JSON import command | .NET build passed without warnings; HTTP response not directly tested |
| 14 | `f583bc4` | Remove an unreferenced private Excel validation method | Reference search found only the definition; .NET build passed without warnings |
| 15 | `87fe2d7` | Remove unreferenced store-name helper and role-permission seeder helper | Reference search found only their definitions; .NET build passed without warnings |
| 16 | `e1cd5f9` | Remove 14 empty, unreferenced frontend and API placeholders | Snapshot reference search found no usage; 6/6 frontend tests, lint, frontend build and .NET build passed; no browser workflow test |
| 17 | `bdfde5f` | Remove five private, unreferenced legacy report export helpers | Reference search found only declarations; .NET build passed without warnings; isolated PDF smoke recorded below |
| 18 | `02085d7` | Move six total-report headings to centralized AR/EN resources without changing their text | .NET build passed; isolated PDF smoke 89 PASS and 0 FAIL; representative AR/EN PDF text and rendered pages identical to pre-change output |
| 19 | `aeaacf5` | Centralize six indicator/status heading keys and reuse item-count label | .NET build passed; PDF smoke 89 PASS and 0 FAIL; four AR/EN PDFs retained identical text, page counts and all 35 rendered pages |
| 20 | `4888f0b` | Move 57 dashboard export label pairs to AR/EN resources and remove the old label file | 57/57 pairs checked against backup; .NET build and PDF smoke 89 PASS/0 FAIL; six PDF samples retain non-date text and page counts; render differences limited to report-date footer |
| 21 | This commit | Move 43 comparison export AR/EN pairs to backend localization resources via LocalizationService; update stale review-filter test assertion | 43/43 pairs checked against original; 23/23 selected tests and .NET build passed; authenticated export not tested |

Verified local/remote HEAD before Batch 20: `aeaacf5265a67f1f5260789c747e5957d95d97f0`, matching origin. Confirm the new commit against origin after pushing. Untracked local backups and reports remain outside these commits.

Business guardrail: keep the current import validation and calculation behavior unchanged during cleanup. Blank quantity/price values are meaningful to the user, while the current Excel validator rejects them; this mismatch needs a separately scoped, tested behavior decision. The previously proposed required-value patch was withdrawn and never applied.

## Batch 17 PDF verification

The isolated ExecutivePdfSmoke tool uses synthetic data and does not connect to the API or database. Its captured run reported 89 PASS lines and zero FAIL lines. Six selected AR/EN PDFs opened successfully, each with two A4 pages and nonempty text. Visual review of all twelve pages found no blank page or obvious clipping. Long synthetic Arabic branch names wrap and shrink in the executive table; review real branch names before production acceptance. A live authenticated export remains untested.

Production reports must derive values from actual data. New user-facing AR/EN text belongs in localization resources, not inline report code. Existing inline report labels require a separate behavior-preserving localization audit; this verification did not change them.

## Next audit gates

1. Run authenticated AR/EN API checks for preview validation and the legacy response shape; confirm `.xlsx` and the 20 MiB boundary in a safe test environment.
2. Exercise a real comparison/dashboard Excel export after Batch 10; verify empty names and chart package integrity.
3. Audit authorization and input validation on legacy JSON confirm and replacement endpoints before considering their removal or behavior changes. Preserve existing clients until usage is established.
4. Inventory remaining duplicated services, translation keys and file layout with reference searches before deleting or moving anything.
5. Reconcile the three branches, then run representative backend/frontend and workflow regression checks. Do not merge or deploy as part of the cleanup audit.

Update this file in the same reviewed commit as each future completed batch. Record failure and pending verification honestly.
