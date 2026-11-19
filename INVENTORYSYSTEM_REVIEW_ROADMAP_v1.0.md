# InventorySystem — Enterprise Full-Stack Review Roadmap

**Roadmap version:** 1.0 (2026-11-07)
**Status:** BASELINE — newly agreed plan; do not retroactively mark stages complete
**Source of scope:** uploaded `InventorySystem_Full_Code_Review.zip`, first-pass repository audit, and user's stated objective of a clean, secure, professional, maintainable backend/frontend before completing the Financial Analysis UI.

> **Important:** This is a **newly reconstructed and fixed 10-stage plan**, NOT a claim that the lost original ten-stage wording has been recovered. Once accepted, retain these IDs and names. Any scope change requires a recorded change log and user agreement.

## Completion rules — mandatory for every stage
1. Create a baseline inventory of the exact files and commit/working-tree state affected.
2. Produce a change list with reasons; delete only after verifying usages/imports and checking dynamic references.
3. Preserve existing business rules, DB data and API contracts unless an explicitly approved change is necessary.
4. Run relevant compile/build, lint, tests, and an appropriate runtime regression check for changed components.
5. Record evidence: command, result, key test counts, failures/limitations, and source change list.
6. Update this document: status, tasks, blockers, date, evidence, and next stage. Stage becomes `DONE` only after **every acceptance criterion** is satisfied. Never infer progress from number of chats/commands or tests alone.
7. Do not commit, push, migrate, or delete without reviewing the exact affected paths and intended environment; production data requires a backup, deployment plan, and confirmation.

**Status vocabulary:** `NOT STARTED`, `IN PROGRESS`, `BLOCKED`, `READY FOR REVIEW`, `DONE`.
**Progress metric:** verified DONE stages / 10 (equal-stage milestone count, **not** estimated implementation effort). For an in-progress stage report completed criteria out of total criteria; no invented percentage.
**Baseline verified DONE count on 2026-11-07:** **0/10** under this *new* plan. This does **not** mean earlier development or security work was lost; it means it has not yet met this plan's verification gates.

## The fixed ten stages

| ID | Stage | What is included | Acceptance evidence (minimum) | Baseline status |
|---|---|---|---|---|
| **01** | **Baseline, Inventory & Risk Register** | Map the solution, actual frontend working directory, active routes, dependency graph, duplicate/backup/release artifacts; record Git changes, deployed vs local environment; create issue register | Versioned inventory, active import map, deletion candidates, severity-ranked risk list, confirmed code baseline, documentation | **IN PROGRESS** |
| **02** | **Repository Structure & Dead-Code Cleanup** | Standardize folder/module boundaries, remove *verified* unused legacy components/backups/test scaffolds, resolve duplicate frontend Vite roots, ignore build artifacts | File-by-file keep/move/delete evidence; no broken imports; Git diff reviewed; clean build and smoke checks | NOT STARTED |
| **03** | **Backend Architecture & Code Quality** | Audit API/Application/Domain/Infrastructure boundaries; Controller/DTO/CQRS/validators/service responsibilities; dependency injection, logging, maintainability, formatting; split oversized files only when safe | Contract-preserving refactors, targeted tests, .NET full build, no unexplained behavior changes; compact C# style preserved | NOT STARTED |
| **04** | **Frontend Architecture & Code Quality** | React components/screens/modules, hooks/contexts, services, routing, permissions, performance, API error and download consistency, styles, reusable UI | Authoritative imports, eliminated verified duplicates, lint/build, navigation/auth smoke checks; RTL preserved | NOT STARTED |
| **05** | **Database Integrity & Financial Business Rules** | EF migrations/schema/indexes/constraints, branch mappings, financial periods, transaction logic, versioning/concurrent uploads, queries and performance, safe migrations | Isolated SQL integration tests including version clashes, rollback, cancellation, commit ambiguity; migration verified against intended environment; no data loss | NOT STARTED |
| **06** | **Security Audit & Remediation** | Authentication/JWT/revocation, authorization/IDOR, uploads, CORS/proxy, XSS/token storage, secrets/logging, error disclosure, rate limiting, dependency advisories | Endpoint-role/IDOR test matrix, documented mitigations, validated config with secrets redacted, high/critical findings resolved or explicitly accepted | NOT STARTED |
| **07** | **Localization, UX Contracts & Consistency** | All user-facing backend/frontend error messages Arabic/English, RTL, validation labels, API error contracts and number/date handling | Translation key coverage, AR/EN and RTL checks, no unintended hardcoded user-facing errors; contract tests | NOT STARTED |
| **08** | **Automated Testing & End-to-End Regression** | Unit, integration, SQL isolation, API contract, React UI and end-to-end flows; include inventory + financial cases, permission matrix | Recorded reproducible commands, green .NET and frontend build/lint/test suites, documented coverage/gaps and exploratory smoke checklist | NOT STARTED |
| **09** | **Financial Analysis UI Readiness & Implementation Handoff** | Validate existing API/DTO/service contracts, screens/workflows, design and reuse conventions; align Income/Position/Transfer/Settlement/periods/uploads with backend | Reviewed contract matrix, UI sitemap and component/service plan, agreed gaps fixed; ready to implement/customize Financial Analysis UI without structural rework | NOT STARTED |
| **10** | **Final Clean Audit, Documentation & Release Readiness** | Final regression and security spot-check, deployment/backup/monitoring configuration, repository hygiene, staged diff review, changelog, rollback plan | Final clean verification record, unresolved risk register, approved commit/push/deployment steps, roadmap + README updated | NOT STARTED |

## Verified work from the earlier security/hardening effort — **carry forward, not stage completion**
- Previous security sub-stages 1–5 had been reported complete; **not yet revalidated against this repository-wide roadmap**.
- Financial upload changes include path/size protections, localized Excel validation, and transaction/cancellation/conflict handling.
- `20261107065024_AddFinancialUploadSlotVersionUniqueIndex` was generated and applied successfully to the configured database; `dotnet ef migrations list` displayed it.
- Last reported full .NET solution build succeeded, and **21/21** xUnit tests passed; `git diff --check` succeeded.
- **Outstanding:** concurrency/fault-injection integration verification, IDOR/access review, production configuration inspection, React build/lint; these tests cannot be assumed to pass.
- The Git changes were staged but user had not confirmed a commit; `.bak` files remained untracked; no blind cleanup.

## Findings from first ZIP inspection to route into stages
- Parallel `frontend/src/screens/...` and `frontend/src/modules/inventory/...` implementations, mixed `AppRoutes` imports (01/02/04).
- Two Vite/package roots, source backups, `publish/` artifact in archive (01/02).
- Financial upload concurrency relies partly on identifying SQL index names via exception text; missing fault tests (05/06/08).
- Hardcoded English errors in Financial Upload controller/validator and frontend service (07).
- Oversized Excel/report exporters/parser; only refactor with golden-file tests (03/08).
- `localStorage` JWT/XSS tradeoff, role/IDOR test gaps, secret-bearing config not included in ZIP (06).
- Financial UI placeholder/unfinished workflows (09).

## Stage record template — copy/update at each closure
```text
Stage ID / fixed name:
Status:
Start date / closure date:
Baseline Git commit and working tree:
Scope/files inspected:
Changes made (paths + rationale):
Deleted files (proof of unused references):
Tests/build/lint/run and actual results:
Security/DB impact and rollback plan:
Known limitations and blockers:
Acceptance criteria met [N/N]:
Approval / commit hash (if applicable):
Next stage:
```

## Change log
| Date | Change | Reason |
|---|---|---|
| 2026-11-07 | New v1.0 roadmap; fixed stage IDs 01–10, evidence-based closure rule, initial status | Reconstruct a stable plan from user objective and repository audit after original plan's wording was lost |

**First action for Stage 01:** verify repository entrypoints and active imports; list actual version-controlled files, changed/staged files, and candidate duplicate/backup assets. Do not delete yet.

## Stage 02 Completion Record — 2026-11-07

Status: COMPLETED
Scope: Repository Structure & Dead-Code Cleanup

Verified:
- Legacy frontend screens and components moved to external quarantine.
- Six unused root Inventory services moved to quarantine.
- Seven frontend backup files moved to quarantine.
- Thirty-six backend backup files moved to quarantine.
- Frontend production build passed (288 modules).
- Backend solution build passed.
- Automated tests passed: 21/21, zero failures.
- Git diff --check passed.
- Runtime smoke test passed for principal Inventory and Financial Analysis pages.

Deferred:
- Full module architecture restructuring: Stage 04.
- Financial business-rule verification: Stage 05.
- Reports comparison endpoint performance: Stage 04/08.
- Financial period text encoding: Stage 07.
- Complete functional and E2E regression: Stage 08.
- Production release readiness: Stage 10.

Safety:
- Quarantined files preserved outside repository.
- No database changes performed during cleanup.
- No commit or push performed.
---

## Stage 03 - Official Closure
<!-- STAGE03_OFFICIAL_CLOSURE_20261108 -->

Status: COMPLETED WITH DOCUMENTED RISKS
Accepted: 2026-11-08
Next Stage: 04 - Frontend Architecture & Code Quality

Verification:
- API build: passed, 0 warnings, 0 errors
- Backend regression: 35 passed, 0 failed
- Git diff --check: passed

Completed:
- Financial upload validator safety
- Financial upload concurrency and failure tests
- Financial Excel parser cancellation checks
- Branch and store seeder preservation
- Existing-user Manager role restoration prevented
- Inventory import rollback cancellation safety
- Inventory transaction rollback integration test

Open risks:
- Duplicate InventorySessions feature trees (22 files)
- Financial upload orphan-file recovery
- Broader financial export output regression coverage
- Additional end-to-end and operational test coverage

Constraints:
- Preserve existing financial calculation rules
- Preserve inventory comparison business logic
- Do not modify production data without separate approval
- No commit or push performed by this closure

---

## Stage 04 - Frontend Architecture & Code Quality
<!-- STAGE04_REVIEW_20261111 -->

Status: DONE
Review date: 2026-11-11
Next Stage: 05 - Database Integrity & Financial Business Rules

Verified code results:
- Frontend production build: PASSED, 295 modules.
- Full ESLint: PASSED, 0 errors, 0 warnings.
- Git diff --check: PASSED.
- No commit or push performed.

Completed work:
- Frontend localization duplicate cleanup.
- Context/provider and hook separation.
- Branch, Store, Role and User form cleanup.
- Pagination cleanup for Branches, Stores and Users.
- Initial data-loading cleanup for Branches, Stores and Users.
- AuditLog details lifecycle and data-loading cleanup.
- RolesPermissions and FinancialHome loading cleanup.
- Consolidated Inventory and Financial React Hooks cleanup across eight JSX files.
- Final removal of two verified unused callback declarations.
- Home runtime initialization-order fix identified after consolidated changes.

Runtime verification:
- Branches, Stores, Users and AuditLogDetails runtime checks passed.
- User reported remaining combined functional checks passed.
- A subsequent Home runtime ReferenceError was reported and a corrective script provided.
- Financial Analysis Dashboard was subsequently shown rendering data.
- User confirmed Inventory Home works after the correction.

Known limitations and follow-up:
- User confirmed Home access and permissions work correctly.
- Financial period separator encoding remains a Stage 07 issue.
- Broader automated end-to-end coverage remains Stage 08 scope.
- Vite reported a non-failing bundle-size advisory.
- Revalidate screen behaviour if subsequent changes affect React loading or session transitions.
- Existing duplicate InventorySessions feature-tree risk remains documented from Stage 03.

Data and safety:
- No database migration or production data modification performed in this stage cleanup.
- External backups retained.
- No commit or push performed.

Acceptance:
- Code-level build, lint and diff checks: PASSED.
- Functional acceptance: PASSED, confirmed by user on 2026-11-11.
- Stage 04 officially accepted and closed on 2026-11-11.

### Official Closure
<!-- STAGE04_OFFICIAL_CLOSURE_20261111 -->

Closure date: 2026-11-11
Final status: DONE
Acceptance: User confirmed functional checks, including Home runtime and access permissions.
Verification: Frontend build passed; full ESLint 0 errors / 0 warnings; Git diff --check passed.
Open deferred work: Financial date encoding (Stage 07), broader E2E regression (Stage 08), Vite bundle-size advisory, and documented duplicate feature-tree risk.
Database changes: None performed for this closure.
Git: No commit or push performed.
Next: Stage 05 - Database Integrity & Financial Business Rules.

---

## Stage 05 - Database Integrity & Financial Business Rules
<!-- STAGE05_PROGRESS_20261111 -->

Status: IN PROGRESS
Review date: 2026-11-11
Baseline commit: bf1bdc6
Branch: feature/financial-analysis

Verified:
- Batch 01: .NET 10 test project build passed; 23/23 selected financial tests passed.
- Batch 02: SQL integration tests and database source dependencies inventoried.
- Batch 03: Isolated SQL LocalDB verified; three financial migrations and nine financial indexes observed.
- Batch 04: Financial SQL integration tests passed, 9/9.
- Batch 05: Test database contained zero financial periods, zero uploads and zero active branches.
- Batch 06: Index definitions and existing test coverage inspected.
- Batch 07: Overlapping periods accepted by SQL; transaction rollback verified with BeforeCount=0 and AfterCount=0.
- No production database modifications or migrations performed.

Approved financial business rule:
- Overlapping financial periods ARE ALLOWED.
- Every financial period is independent with its own uploads and analysis.
- Do NOT add overlap-prevention validators or database constraints.
- Approved by user on 2026-11-11.

Open verification:
- Active upload uniqueness uses IsActive=1; version uniqueness uses IsDeleted=0.
- Validate soft-delete and active-upload consistency through isolated regression tests.
- Validate period approval when active branch membership changes.
- Verify branch mapping and exclusion rules.
- Evaluate transaction commit ambiguity and remaining failure-path tests.
- Do not change existing financial calculations or branch rules without evidence.

Deferred:
- Localization of financial period messages: Stage 07.
- Wider end-to-end regression: Stage 08.

Status remains IN PROGRESS until all Stage 05 acceptance criteria are verified.
No commit or push performed for Stage 05 at this point.

<!-- STAGE05_BATCH18_20261112 -->
### Stage 05 - Evidence and Risk Review (2026-11-12)

Status: IN PROGRESS. Stage not approved for closure.

Verified evidence:
- Batch 17: 41/41 backend tests passed, 0 failures, 0 warnings, 0 build errors.
- Isolated SQL LocalDB: FinancialPeriods=0 and FinancialUploads=0 after the suite.
- Batch 15: Test parallelization disabled to prevent shared-LocalDB deadlocks.
- Batch 16: Successful financial-period approval and Audit failure rollback both passed.
- No production migration, commit, or push performed in these batches.
- Overlapping financial periods are permitted. Each period has independent files and analysis. Do not add overlap prevention.

Open findings:
- F05-01 [MEDIUM / UNRESOLVED]: Active-slot unique index filters IsActive=1 without IsDeleted=0. A deleted-but-active upload can block replacement. Verify reachable application paths before deciding remediation.
- F05-02 [LOCALIZATION / DEFERRED TO STAGE 07]: DeleteFinancialPeriodCommandHandler has a hardcoded English exception. Replace using the existing localization mechanism; do not introduce a new mechanism.
- F05-03 [TRANSACTION / UNVERIFIED]: Commit failure or ambiguous commit outcome is not covered by a dedicated test. Assess retry and transaction semantics before Stage 05 closure.
- F05-04 [DATA MAPPING / UNVERIFIED]: Complete Branch Mapping verification against authoritative branch data and parser behavior.

Acceptance for Stage 05 closure:
- Resolve or formally accept documented Stage 05 risks with rationale and evidence.
- Confirm no unauthorized business rule, production database, or security changes.
- Record final tests and explicit approval before marking DONE.

<!-- STAGE05_BATCH20_20261112 -->
### Stage 05 - Consolidated Risk Disposition (2026-11-12)

Status: IN PROGRESS - pending final business/data verification and acceptance.

Evidence: Batch 17 full suite 41/41 passed; Batch 19 source review.

F05-01 - RETAIN CURRENT INDEX / MONITOR
No FinancialUpload soft-delete write was identified by the Batch 19 search.
The SQL deleted-active collision was reproduced previously.
Absence of a search match does not prove all application paths are safe.
Do not modify the unique index without a verified workflow and migration plan.

F05-02 - DEFERRED TO STAGE 07
DeleteFinancialPeriodCommandHandler uses a hardcoded English message.
Fix using the existing AR/EN localization mechanism.

F05-03 - RESIDUAL TRANSACTION RISK
Financial upload flow tracks commitAttempted and rollbackSucceeded.
Financial period create/update/delete/approve handlers use simpler transaction handling.
A thrown CommitAsync exception does not necessarily prove a rollback occurred.
Do not introduce automatic retry or unsafe compensating writes.
Record ambiguous commit outcome for targeted security/reliability review.

F05-04 - PENDING AUTHORITATIVE BRANCH VALIDATION
Financial branch filters consistently exclude 0, 001, and 002 in reviewed paths.
Parser normalization and branch mappings still require comparison against
authoritative branch master data, including old 015 and active 024.

Stage 05 closure gates:
- Verify financial branch mapping against approved master data.
- Resolve or explicitly accept F05-01 and F05-03 with owner/rationale.
- Preserve overlap-allowed business rule.
- Final acceptance and evidence-based status update required.

No application logic, schema, production data, or deployment changes authorized.

<!-- STAGE05_BATCH22_DECISIONS -->
### Stage 05 - Consolidated Decisions

Status: FINAL ACCEPTANCE PENDING.

Verified:
- Full backend regression: 41/41 PASSED.
- Build: zero errors and warnings.
- Isolated LocalDB clean after regression.
- Financial period overlap remains permitted.
- Financial periods remain independent.

F05-04 - BUSINESS CONFIRMED:
The business owner confirmed the existing Branch Mapping is correct.
The approved existing mapping is retained, including old 015 inactive
and new 024 active. No further branch master comparison requested.
This is business confirmation, not an independent production DB audit.

F05-01 - DOCUMENTED RESIDUAL RISK:
The deleted-active upload/index collision was reproduced in SQL.
No reachable FinancialUpload soft-delete writer was identified in
the reviewed source. The current index remains unchanged.
Do not treat absence of a writer as proof that the issue is impossible.
Review if an upload deletion workflow is introduced or identified.

F05-03 - SECURITY FOLLOW-UP REQUIRED:
Financial period handlers require further assessment of ambiguous
CommitAsync outcomes, potential retry behavior, and consistency.
A successful Rollback test does not prove safety after an uncertain commit.
No automatic transaction retry or schema modification is authorized.
Carry the finding into Stage 06 security and reliability review.

F05-02 - STAGE 07:
Replace the identified hardcoded exception with the existing AR/EN
localization mechanism.

Closure prerequisites:
- Explicitly accept or resolve residual F05-01 and F05-03 risks.
- Keep F05-03 visible as an open Stage 06 finding.
- Record evidence-based Stage 05 acceptance before marking DONE.
- Do not alter the fixed ten-stage roadmap order or names.

Application source changes: NONE.
Database migrations or production data modifications: NONE.
Commit/Push: NONE.

### Stage 05 - Official Closure
<!-- STAGE05_OFFICIAL_CLOSURE_20261119 -->
Closure decision: COMPLETED WITH DOCUMENTED LIMITATIONS (2026-11-19).
Branch: feature/financial-analysis. Commit/Push: NONE.

Accepted evidence:
- F05-01: soft-delete / active-upload unique-slot regression checks passed in the isolated test environment.
- F05-03: commit-outcome verification and request-key idempotency implemented; backend Batch 29: 46/46 tests passed; targeted concurrency tests: 2/2; API build: 0 warnings and 0 errors.
- Isolated LocalDB migration 20261119110333_Stage05FinancialRequestIdempotency20261119-140248 applied successfully; FinancialPeriodRequests and indexes created.
- Swagger HTTP: create 201 with period ID 317; identical-key replay 201 with same ID; changed payload with same key 409.
- Controlled isolated ASP.NET HTTP probe: missing key 400; simulated FinancialCommitIndeterminateException 503 with no exception details in response. Probe did not use a database or production authentication.
- Git branch confirmed and previous diff --check succeeded; snapshot semantic diff ignoring whitespace contained 47 added lines for the new entity.

Documented limitations / deferred work:
- No live SQL Server lost-commit-acknowledgement fault injection was performed; the isolated HTTP 503 test proves HTTP exception mapping, not real SQL fault recovery.
- Batch 32 Git whitespace gate produced trailing-whitespace warnings in Roadmap/Snapshot; cleanup/reverification is separate and not represented as passed.
- Snapshot semantic additions were checked by diff summary, not line-by-line formally signed off in this closure.
- F05-02 financial exception localization deferred to Stage 07; broader end-to-end/operational regression coverage deferred to Stage 08.
- Legacy backup files and other untracked worktree files retained; no deletion, commit, push, or production deployment authorized.
- Overlapping financial periods remain allowed and independent. Approved branch mapping is unchanged.

Deployment: NOT APPROVED by this closure. Production migration and release require a separate deployment review and authorization.
Next: Stage 06 according to the existing fixed roadmap, without renumbering or bypassing any stage.

---
