# AI-assisted development evidence

## Purpose

Demonstrate human-directed engineering: planning, prompt design, implementation, validation, correction and improvement. The engineer owns the final decisions. Record representative interactions, not full chat dumps or secrets.

## Tools and workflow

The coding agent is OpenAI Codex in the desktop app. The exact agent version was not recorded. The workflow in AGENTS.md covers context, objective, constraints, acceptance criteria, plan, tests, implementation, review and verified results.

## Evidence template (complete during each slice)

- Slice / requirement IDs:
- Tool and version (if known):
- Actual prompt or representative excerpt:
- AI proposal / code excerpt or commit reference:
- Human review and decision:
- Issues discovered and corrections (if any):
- Edge cases, security and architectural checks:
- Commands executed and actual results (red/green where applicable):
- Remaining risks / limitations:
- Commit reference and review status:

## Initial planning prompt

Read AGENTS.md and the three baseline documents in docs/. Inspect the repository and installed tooling. Plan S0 only. Identify compatible SDK/Angular/Node versions, project references, shared SQLite path, migration ownership and local configuration. List proposed files and verification commands. Do not implement or change files until the plan is approved. Report uncertainties rather than inventing repository state.

## S0 Foundation · December 1, 2026

The user requested a read-only assessment and instructed Codex to “Wait for my approval before executing S0.” Codex read the baseline, checked the tools, confirmed Angular 22 compatibility with the installed Node version, and proposed the S0 scope and acceptance checks. The user installed .NET 10 and subsequently approved the plan. The user asked Codex to “document actual AI contributions, issues, corrections and verification results” and reserved implementation acceptance for review.

Codex created the solution and project references, two MVC hosts, the shared EF Core SQLite configuration, the xUnit checks, a standalone Angular shell with Tailwind, the npm lockfile, and local setup instructions. Domain has no project or package references. Both API hosts use one persistence registration and validate the absolute SQLite path at startup. Integration tests open the native provider from different content roots. Infrastructure owns future migrations, to be applied explicitly using Auth.Api as the EF startup project. Development CORS is limited to the Angular origin. Both hosts use the same configured JWT issuer and audience. Signing keys will be provided locally in S1.

### Issues and corrections

- Codex found the user-installed SDK at `/usr/local/share/dotnet/dotnet`. The shell lacked it on `PATH`, and the sandbox blocked first-run writes under the user profile. Verification used a process-local `PATH` and temporary CLI and package caches.
- The sandbox blocked npm and NuGet DNS and denied MSBuild’s local sockets. The authorized retries restored dependencies and ran the tests and loopback smoke checks.
- The first test build failed with CS0718 because Codex had used static `Program` classes as `WebApplicationFactory<T>` type arguments. Codex made the classes non-static, retaining static entry points. The corrected tests then ran against the empty hosts and reproduced the intended failures.
- The first post-implementation test run passed three cases and failed a path comparison. SQLite canonicalizes macOS’s `/var` alias to `/private/var`. Codex updated the test to assert the configured path on each connection before opening, compare the two absolute paths reported by SQLite, and confirm the requested file exists.

### Executed verification

| Check | Observed result |
| --- | --- |
| `dotnet --info`, `dotnet restore --disable-parallel` | Arm64 SDK 10.0.404 and ASP.NET Core runtime 10.0.15. All seven projects restored. |
| `dotnet test tests/Api.Tests --no-restore` before host implementation | Three cases failed. The health endpoint returned 404 and the two invalid-path cases started without throwing. |
| `dotnet build --no-restore` and `dotnet test --no-build` after corrections | Build had zero warnings and zero errors. Four tests passed with zero failures and zero skips. They exercise both MVC health endpoints, startup validation, the shared file, a literal semicolon in a SQLite path, and foreign-key enforcement. |
| `dotnet run --project … --no-build` and `curl --fail` | Both hosts ran on their documented loopback ports from separate working directories and returned `Healthy`. Both returned the configured CORS origin for an allowed preflight and withheld it for a different origin. |
| `npm install`, cached `npm ci`, `npm ls`, and `npm run build -- --configuration production` | Build passed using Node 26.13.1, npm 11.20.0, Angular CLI 22.3.0, Angular Core 22.3.2, TypeScript 6.0.3, Tailwind and its PostCSS adapter 4.3.5, and PostCSS 8.5.34. The initial install reported zero vulnerabilities. npm warned about native dependency install scripts. The locked install and production build completed. |
| `npm start` and headless Opera | Browser computed the heading’s Tailwind styles as `30px` and weight `700`. No uncaught page exceptions were observed. |
| `dotnet sln list`, `git diff --check`, and file audit | The solution lists all seven projects. The whitespace checks passed for the tracked diff and 38 new files. The reviewed tracked and pending file paths contained no symlinks or generated build outputs. |

S0 covers the foundation. The first migration, Identity and JWT behavior, leave rules, and approval concurrency are scheduled for later slices. Human implementation review is pending. No commit was created.

## S1 Authentication · December 2, 2026

The user requested a plan for FR-01, FR-08, and BR-01/02, approved it, and asked Codex to “document actual AI contributions, issues, corrections and verification results.” The user reserved implementation acceptance and the commit for their review.

Codex wrote HTTP and SQLite tests before implementing authentication. It added the application authentication use case, Identity persistence and the first migration, an explicit manager seed command, MVC auth endpoints, shared bearer validation, and Angular registration, sign-in, guarded profile, and logout. The README records one local setup path for both hosts.

Registration takes only name, email, and password. The application supplies 20 days and Identity creates the user and Employee membership in one SQLite transaction. A unique normalized username backs duplicate protection because the email also serves as the username. The rollback test forces a role insert to fail and checks that the user row is absent. The manager seeder rejects an existing employee email and preserves an existing manager's password on repeat runs.

Both hosts validate the same JWT issuer, audience, key, algorithm, and expiry. Login responses prevent caching, and Angular keeps the token in memory and compares parsed origins before attaching it. Tests use synthetic accounts, temporary SQLite databases, and generated signing keys. A manager-only test controller exercises authorization in Leave.Api before S2 introduces product endpoints.

### Issues and corrections

- The first three tests ran against S0 and failed. Registration and public info returned 404, and the Leave.Api test endpoint raised a missing challenge-scheme error.
- The first NuGet restore reported NU1510 for the S0 options configuration package after Codex added the ASP.NET Core framework reference. Codex removed the redundant explicit dependency and restored again.
- The first backend build and migration generation succeeded with a nullable warning. Identity's username validator is disabled when the allowed-characters string is empty because the username is the validated email. Codex replaced the null setting with an empty string. The final build reported zero warnings.
- During review Codex added a no-store header for login and profile responses and simplified the Angular session to an in-memory field. Backend and browser checks ran again after those edits.

### Executed verification

| Check | Observed result |
| --- | --- |
| `dotnet test tests/Api.Tests --no-restore --filter FullyQualifiedName~AuthenticationTests` against S0 | Three expected failures before implementation. |
| `dotnet restore --disable-parallel` and `dotnet tool restore` | Restored the seven projects and the pinned EF CLI 10.0.15. The retry after removing the duplicate reference completed without the NU1510 warning. |
| `dotnet build --no-restore` and `dotnet test --no-build` | Zero build warnings and errors. All 16 xUnit cases passed with zero skips. These included employee-only registration, password hashing, duplicate email handling, rollback, manager seeding and sign-in, public access, protected profile, role-based 403, and invalid JWT variants across both hosts. |
| `dotnet ef migrations has-pending-model-changes`, two `dotnet ef database update` runs and two `--seed-manager` runs | No pending model changes. The initial migration applied to fresh temporary SQLite. The second update applied nothing. Manager setup succeeded twice, and SQLite listed the Employee and Manager roles. |
| `npm run build -- --configuration production` | Angular production build passed. |
| Both loopback APIs, `npm start`, and headless Opera | The browser registered an employee, rejected a wrong password, loaded employee and manager profiles, and returned to sign-in after logout and refresh. Network inspection confirmed the bearer header on both configured API origins. The unrelated loopback server received no authorization header. No uncaught page exceptions were observed. |
| `git diff --check` and file audit | Whitespace and file checks passed. No symlinks, SQLite files, generated build artifacts, or runtime credentials were found among the reviewed project files. Git ignores the local env file and database. |

Product leave endpoints and balance display belong to S2. Human implementation review is pending. No commit was created.

## S2 Create and read leave requests · December 2, 2026

The user committed S1 as `c94dd1d`, approved the S2 plan for FR-02/03 and BR-03–07/09, and reserved the S2 commit and S3 for review. Codex proposed using a SQLite write transaction to protect the overlap and balance checks, and using `409` for conflicts with existing leave or available balance.

Codex added a framework-free leave request model, date and reason rules, a business clock backed by the configured La Paz timezone, a focused repository, and the SQLite migration. It added four employee endpoints and the Angular balance, list, detail, and create form. The API scopes requests to the authenticated employee. Client-supplied owner, duration, and status fields do not affect the stored request.

### Issues and corrections

- Codex wrote three HTTP acceptance tests before implementing the endpoints. The S1 baseline returned 404 where the tests expected 201 or 403. Both competing submissions returned 404. The same tests passed after the routes, authorization, and persistence were added.
- Codex checked Microsoft.Data.Sqlite 10.0.15’s transaction implementation. The configured serializable transaction starts with an immediate write lock, so a competing create cannot pass its overlap checks while an earlier insert is uncommitted. The repository maps SQLite busy and locked results to a distinct retryable conflict. The review added a controller test for that response. The live SQLite integration test covers competing creates, and the lock timeout response was checked at the controller boundary.
- The pending balance examples use real SQLite rows. Approved and rejected rows are arranged as fixtures to verify overlap behavior. The application exposes the manager decision workflow in S4.

### Executed verification

| Check | Observed result |
| --- | --- |
| `dotnet test tests/Api.Tests --no-restore --filter FullyQualifiedName~LeaveRequestTests` against S1 | Three expected failures before implementation. |
| `dotnet restore --disable-parallel`, `dotnet build --no-restore`, and `dotnet test --no-build` | Restore completed. The final build had zero warnings and errors. All 40 cases passed with zero skips. Domain tests covered business days and trimmed reasons. HTTP and SQLite tests covered La Paz midnight, year boundaries, owner isolation, 401/403, overlap by status, balance, and two competing submissions with exactly one persisted request. |
| `dotnet ef database update InitialIdentity`, manager seed, `dotnet ef database update`, and `dotnet ef migrations has-pending-model-changes` using Auth.Api | Upgraded a temporary S1 SQLite database to `20261202152447_AddLeaveRequests`. The existing manager ID was preserved and the new request table started empty. EF reported no pending model changes. |
| `npm run build -- --configuration production` | Angular production build passed. |
| Both loopback APIs, `npm start`, and headless Opera | At a 390px viewport, an employee signed in and saw 20 days and an empty list. The form displayed weekend validation and overlap feedback. The Friday–Monday request showed two business days, Pending, and the trimmed reason. The balance stayed at 20 and SQLite contained one request. No uncaught page exceptions were observed. |
| `git diff --check` and file audit | Whitespace checks passed. The reviewed tracked and pending files contained no symlinks, databases, generated build outputs, or runtime credentials. Git ignored the local env and database paths. |

Editing and withdrawal belong to S3. Manager review and decisions belong to S4. Human implementation review is pending. No commit was created.

## S3 Edit and withdraw leave requests · December 2, 2026

The user committed S2 as `09335f4` and approved S3 for FR-04/05 and BR-03–09. Codex proposed a request version to detect an edit or withdrawal submitted from an older page. The user reserved the S3 commit and S4 for review.

Codex added a shared domain validation path and reused the SQLite balance and overlap checks for edits. The transactional write path checks owner, pending state, and version before updating or deleting. EF maps the version as a concurrency token. The migration assigns existing requests version 1. Codex added the versioned MVC endpoints, shared Angular form fields, confirmed withdrawal, and a reload action after stale writes.

### Issues and corrections

- The first three S3 HTTP tests received `405` against S2. They passed after the edit and withdrawal endpoints were implemented.
- The first browser attempt found the default ports occupied. The smoke script treated the already-running S2 services as ready and created the synthetic employee `browser-leave@example.test` and a pending request for December 4–7 with reason “Family visit” in `.local/leave.db`. The subsequent `PUT` returned `405`. A read-only query confirmed that both synthetic records remain. Codex corrected the harness to check unused ports before starting, wait for its own processes, and run a temporary Angular workspace and SQLite database on dedicated ports.

### Executed verification

| Check | Observed result |
| --- | --- |
| Filtered xUnit run against S2 | Three expected pre-implementation failures with `405`. |
| `dotnet build --no-restore` and `dotnet test --no-build` | Zero build warnings and errors. All 51 xUnit cases passed with zero skips. Tests covered self-exclusion, date and reason revalidation, balance and overlap, stale versions, foreign and finalized requests, and a `204` withdrawal with unchanged balance. |
| Competing SQLite writes | An overlapping create and edit could not both persist. A withdrawal and a test-controlled conditional status update had exactly one winner. Assertions checked the final persisted state. |
| `dotnet ef database update AddLeaveRequests`, S2 fixture, `dotnet ef database update`, and `dotnet ef migrations has-pending-model-changes` | The temporary S2 database kept the existing request fields and backfilled `Version=1` through `20261202163127_AddLeaveRequestVersion`. EF reported no pending model changes. |
| `npm run build -- --configuration production` | Angular production build passed. |
| Both APIs, Angular, and headless Opera on isolated loopback ports | At a 390px viewport, the edit form prefilled the pending request. A second session made the first edit stale. The draft remained visible until reload. A fresh edit recalculated the duration, cancellation kept the request, and confirmation removed it. The balance stayed at 20. The migrated S2 fixture was the only leave request remaining in the temporary database. |
| `git diff --check` and file audit | Whitespace checks passed. The reviewed tracked and pending files included no symlinks, database files, or generated build artifacts. |

The status-change race used a SQLite test statement. Manager decision endpoints and atomic approval deductions belong to S4. Human implementation review is pending. No commit was created.

## S4 Manager review and decisions · December 2, 2026

The user committed S3 as `808829a` and approved S4 for FR-06/07 and BR-07–10. Codex proposed reusing the request version and SQLite write transaction for both decisions. The user reserved implementation acceptance, the commit, and S5 for review.

Codex added manager list and detail access, versioned approval and rejection endpoints, reviewer metadata, and the Angular review workflow. Employee reads remain owner-scoped. Approval locks the write before reading the pending request, conditionally deducts the allowance, and saves the request decision and new version in the same transaction. Rejection saves the decision without deducting days. The manager ID comes from the authenticated principal.

### Issues and corrections

- Three HTTP tests failed against S3. Manager review returned `403`, and calls to the future decision routes returned `404`.
- The first S4 test run found that EF could not translate the manager sort and detail filter after constructing the review record. Codex moved filtering and ordering ahead of the projection. All affected integration tests passed on rerun.
- Review identified that a stale Identity user snapshot could overwrite the deducted allowance. Codex made the deduction update the Identity concurrency stamp in the same statement. A test loaded an employee in Auth.Api, approved leave through Leave.Api, then verified that the old Identity update was rejected and the reduced balance remained.
- EF generated a SQLite table rebuild for the new reviewer foreign key. The first migration run completed with a warning that disabling foreign keys ran outside a transaction. Codex changed the uncommitted migration to add the nullable reviewer column and its foreign key together. The corrected upgrade, rollback, and reapply completed without that warning on a populated temporary S3 database.

### Executed verification

| Check | Observed result |
| --- | --- |
| Filtered xUnit run against S3 | Three expected failures before implementation. |
| `dotnet build --no-restore` and `dotnet test --no-build` | Zero build warnings and errors. All 64 tests passed with zero skips. Tests cover role and ownership checks, reviewer metadata, stale versions, immutable final decisions, and rejection keeping the allowance. |
| SQLite concurrency and rollback tests | Duplicate approval deducted once. The 15-day and 10-day approvals against 20 days left exactly one approved request and one pending request. Approval racing withdrawal produced one winner with the matching balance. A SQLite trigger failed the decision write after observing the deducted balance, and both changes rolled back. |
| `dotnet ef database update` for S3 and S4, plus `dotnet ef migrations has-pending-model-changes` | Upgrading, rolling back, and reapplying `20261202211029_AddLeaveReview` preserved the existing request and its version. SQLite confirmed the reviewer foreign key and reported no foreign-key violations. EF reported no pending model changes. |
| `npm run build -- --configuration production` | Angular production build passed. |
| Both APIs, Angular, and headless Opera on verified unused loopback ports | At a 390px viewport the manager saw multiple employees, handled a stale approval by reloading, approved a 12-day request, saw the insufficient-balance message for a 10-day request, and rejected it. The employee saw both final statuses and eight remaining days. SQLite confirmed both decisions and the balance in the temporary database. |
| `git diff --check` and file audit | Whitespace checks passed. The reviewed files included no symlinks, SQLite databases, or generated build outputs. The browser verification used temporary configuration and data. |

Delivery seeding and the clean-clone delivery walkthrough belong to S5. Human implementation review is pending. No commit was created.

## S5 Delivery · December 2, 2026

The user committed S4 as `a31ceba` and approved S5 for FR-09 and the assessment delivery checklist. Codex proposed an explicit local demo seed and a clean-checkout walkthrough. The user reserved the commit for review.

Codex added `--seed-demo` to Auth.Api. The seed creates the manager, two synthetic employees, and four requests in a single transaction. Alex starts at 19 days after one approved day, and Sam starts at 20 with one rejected request. Each employee also has a pending request. Dates follow the La Paz business year. The two synthetic account IDs mark a completed seed so subsequent runs preserve passwords, decisions, edited reasons, balances, and withdrawals. A collision with an existing employee account fails without claiming it.

Codex added development-only OpenAPI documents to both hosts, including bearer security for protected endpoints and version and conflict metadata for decisions. The README records prerequisites, local credential setup, demo accounts, API document links, and the evaluator walkthrough.

### Issues and corrections

- The first OpenAPI test run against S4 returned `401` for both intended Development document URLs. The production absence test already passed. Both document tests passed after the hosts mapped the routes in Development and described public and protected actions separately.
- The sandbox could not resolve GitHub during the first repository visibility check. An authorized anonymous GET to the GitHub API returned `200` and reported `visibility: public`.
- The clean Angular install reported npm's native install-script advisory and zero audit findings. The installation and production build completed.

### Executed verification

| Check | Observed result |
| --- | --- |
| `dotnet test tests/Api.Tests --no-restore --filter FullyQualifiedName~OpenApiTests` against S4 | Two expected failures and one passing production-absence check. |
| Temporary clone of S4 with the pending S5 files copied in | Setup started without local configuration, a database, build outputs, or npm dependencies. The documented development ports remain unchanged. The browser run used verified unused loopback ports and a temporary Angular endpoint override. |
| `dotnet restore`, `dotnet build --no-restore`, `dotnet test --no-build` | Zero build warnings and errors. All 72 xUnit tests passed with zero skips, including demo reruns, reserved-email collisions, year boundaries, and API documentation. |
| `dotnet tool restore`, `dotnet ef database update` through Auth.Api, and `dotnet ef migrations has-pending-model-changes` | The pinned CLI restored, all migrations applied to fresh SQLite, foreign-key checks passed, and EF reported no pending model changes. |
| `dotnet run --project src/Auth.Api -- --seed-demo` and a rerun after the browser demo | The first run produced three users and four requests. The second preserved the browser decisions, Alex's edited reason and 18-day balance, and Sam's 20-day balance. Seed tests separately verified that a withdrawn seeded request stays withdrawn after a rerun. |
| `npm ci` and `npm run build -- --configuration production` | Clean dependency installation and production build passed. |
| Both API hosts, OpenAPI, and headless Opera | Both hosts served their health and documentation endpoints. Employee and manager views fit at 390px and 1440px. Alex edited the pending request, the manager approved it and rejected Sam's, and both employee balances reflected those decisions. A new employee registered, submitted a request, and withdrew it. No uncaught page exceptions were observed. |
| Repository audit and visibility | Whitespace and candidate file checks passed. The audit covered 106 files for symlinks, generated outputs, SQLite files and common credential patterns. An unauthenticated GitHub API response confirmed the repository was public. |

Local delivery verification is complete. Human implementation review, the S5 commit, and submission remain pending. The required 12-hour public window begins at submission.

## My leave redesign · December 3, 2026

The user approved implementing the My leave screen from the existing Stitch project. Codex adapted the desktop and mobile layouts into the Angular dashboard. The page uses the existing balance, request list, and reactive form. The balance meter uses the 20-day allowance in BR-02. The next approved leave is selected by start date using the La Paz business date. Date-only values are formatted in UTC to preserve their calendar dates. The reason counter uses trimmed length, as the validator does. Styles for the wider shell and warm-white form are scoped to My leave.

There were no API, authorization, or persistence changes. The browser workflow used both real API hosts, a fresh temporary SQLite database, synthetic accounts, and isolated loopback ports. Early browser harness attempts had naming conflicts in the temporary script. A sandboxed .NET run could not open its local sockets. The corrected browser harness and the .NET suite ran successfully with local socket access.

| Check | Observed result |
| --- | --- |
| `TZ=America/Los_Angeles node --test web/tests/leave-display.test.ts` | Before implementation, the test run failed because the helper module did not exist. After implementation, both tests passed, covering single-day and ranged dates, and upcoming approved leave at the La Paz midnight boundary. Node emitted a module-type warning for the TypeScript test file. |
| `npm run build -- --configuration production` from `web/` | Angular production build passed. |
| Both API hosts, production bundle, and headless Opera | At 390px and 1440px the dashboard fit without horizontal scrolling and the panels arranged as intended. The workflow verified a visible Tab focus indicator, required fields, reason counting and reset, request creation, overlap feedback, request detail navigation, and manager approval. Approval changed the employee balance from 19 to 17 and surfaced the two-day request as the next approved leave. No uncaught page exceptions were observed. Desktop and mobile captures were inspected. |
| `dotnet test --no-build -m:1` | All 72 existing xUnit cases passed with zero skips. |
| `git diff --check` | Whitespace checks passed. |

Human implementation review is pending. No commit was created.

## Employee request detail redesign · December 3, 2026

The user approved implementing Employee request detail on `ui-redesign`. Codex adapted the Stitch desktop, mobile, edit, and withdrawal frames for FR-04, FR-05, and FR-09. The detail screen reuses the My leave date formatter, status badge, layout, and form fields. Both employee pages now share the same header component. The detail view keeps the saved request visible during editing and confirmation. It shows action feedback and the reload control beside the draft. Finalized requests render as details only.

The existing validators, route guards, API payloads, request versions, and ownership checks continue to handle the workflow. The browser test used isolated loopback hosts and temporary SQLite data with synthetic accounts.

| Check | Observed result |
| --- | --- |
| Isolated Opera workflow against the baseline | Failed as expected because the redesigned detail page heading was absent. |
| `npm run build -- --configuration production` from `web/` | Angular production build passed. |
| `node --test web/tests/leave-display.test.ts` | Both existing date-display tests passed. Node emitted the existing module-type warning. |
| Both API hosts, Angular production bundle, and headless Opera | At 390px and 1440px, the redesigned screen fit without horizontal scrolling. Checked navigation from My leave, prefilled fields and reason count, validation, successful save, withdrawal cancellation and confirmation, unchanged leave balance after withdrawal, finalized read-only view, and signed-out redirect. A separate API session updated the request while the editor was open. The browser preserved the stale draft, disabled saving, and displayed the latest request after reload. A 500-character unbroken reason fit the mobile layout. No uncaught page exceptions were observed. Reviewed captures of both viewports and both inline action states. |
| `dotnet test --no-build -m:1` | All 72 existing xUnit cases passed with zero skips. |
| `git diff --check` | Whitespace checks passed. |

Human implementation review is pending. No commit was created.

## Manager review list redesign · December 3, 2026

The user approved implementing the manager review list on `ui-redesign` for FR-06 and FR-09. Codex adapted the Stitch desktop and phone designs to one Angular table that stacks its cells on narrow screens. It reuses the employee pages’ shell, date formatter, and status badge. The pending and total counts come from the loaded request list. Each request has one keyboard-accessible link with the employee, date, and status in its accessible name. Desktop column headings remain available to assistive technology on mobile. The list uses the existing API order, with pending requests first, and retains loading, empty, and error states.

Manager authorization and decision handling continue through the existing guard and APIs. The redesigned list is read-only and opens the existing request detail. Browser verification used isolated loopback hosts and temporary SQLite data.

| Check | Observed result |
| --- | --- |
| Isolated Opera workflow against the baseline | Failed as expected because the redesigned manager list heading was absent. |
| `npm run build --prefix web -- --configuration production` | Angular production build passed. |
| `node --test web/tests/leave-display.test.ts` | Both existing date-display tests passed with the existing Node module-type warning. |
| Both API hosts, Angular production bundle, and headless Opera | Verified the table at 1440px and stacked rows at 390px without horizontal scrolling. Checked readable dates, pending-first order, Enter-key and whole-row navigation, and signed-out redirect. Approving a request through the existing detail screen reduced pending from two to one and kept the total at four on return. Reviewed both viewport captures. No uncaught page exceptions were observed. |
| `dotnet test --no-build -m:1` | All 72 existing xUnit cases passed with zero skips. |
| `git diff --check` | Whitespace checks passed. |

Human implementation review is pending. No commit was created.

## Manager request detail redesign · December 3, 2026

The user approved implementing Manager request detail on `ui-redesign` for FR-06, FR-07, and FR-09. Codex adapted the desktop, mobile, approval, and rejection Stitch frames. The screen reuses the shared shell, date formatter, status badges, and action styles. The confirmation copy uses the request's business-day count and employee name. The existing component sends the request version, preserves UTC review timestamps, and handles stale decisions through the reload action.

The browser checks used both API hosts, a fresh temporary SQLite database, and synthetic accounts. After an employee updated the pending request through a second session, the stale approval showed the reload action and left the balance at 19 days. Reload showed the revised request. A fresh approval deducted one day. Rejection left the second employee's balance at 20 days. The employee's direct approval attempt returned 403.

| Check | Observed result |
| --- | --- |
| Isolated Opera workflow against the baseline | After updating the harness row selector for the redesigned list, the check reached the existing detail page and failed on the absent redesigned heading. |
| `npm run build --prefix web -- --configuration production` | Angular production build passed. |
| `node --test web/tests/leave-display.test.ts` | Both existing date-display tests passed with the existing Node module-type warning. |
| Both API hosts, Angular production bundle, and headless Opera | Verified desktop at 1440px and mobile at 390px without horizontal scrolling. Checked both inline confirmations, cancellation, conflict reload, balance outcomes, read-only finalized requests with UTC review timestamps, and signed-out redirect. Inspected all four visual captures. One interim assertion matched the timestamp label's source casing instead of its uppercase rendering. The corrected run passed with no uncaught page exceptions. |
| `dotnet test --no-build -m:1` | All 72 existing xUnit cases passed with zero skips. |
| `git diff --check` | Whitespace checks passed. |

Human implementation review is pending. No commit was created.

## Profile redesign · December 3, 2026

The user approved implementing the Stitch Profile design on `ui-redesign` for FR-08 and FR-09. Codex adapted the mobile and desktop references into one Angular template that reuses the shared header, layout, cards, and action styles. Profile displays the name, email, and role from the existing endpoint. It shows the navigation action for the authenticated role and keeps Sign out available while the account loads or reports an error. The existing authentication service, route guards, and sign-out handler manage the session and access behavior.

| Check | Observed result |
| --- | --- |
| Isolated Opera workflow against the baseline | Reached Profile after sign-in and failed as expected because the redesigned heading was absent. |
| `npm run build --prefix web -- --configuration production` | Angular production build passed. |
| `node --test web/tests/leave-display.test.ts` | Both existing date-display tests passed with the existing Node module-type warning. |
| Both API hosts, Angular production bundle, and headless Opera | Checked employee and manager Profile at 390px and 1440px without horizontal scrolling. Verified the account fields, role-specific navigation, keyboard activation, and sign-out for both roles. Direct signed-out access and browser Back after sign-out returned to Sign in. Inspected all four viewport captures. No uncaught page exceptions were observed. The check used synthetic accounts and temporary SQLite data. |
| `dotnet test --no-build -m:1` | All 72 existing xUnit cases passed with zero skips. |
| `git diff --check` | Whitespace checks passed. |

Human implementation review is pending. No commit was created.

## Sign in redesign · December 3, 2026

The user approved implementing the Stitch Sign in design on `ui-redesign` for FR-01, FR-08, and FR-09. Codex adapted one responsive Angular template using the shared Leave Management header, light card, input styles, and primary button. The form keeps its existing reactive bindings, labels, autofill attributes, field validation, error messages, and redirect to Profile. The existing submitting signal now also changes the button label to “Signing in…”. The registration link still opens the existing registration route.

| Check | Observed result |
| --- | --- |
| Isolated Opera workflow against the baseline | Failed as expected because the redesigned Sign in heading was absent. |
| `npm run build --prefix web -- --configuration production` | Angular production build passed. |
| `node --test web/tests/leave-display.test.ts` | Both existing date-display tests passed with the existing Node module-type warning. |
| Both API hosts, Angular production bundle, and headless Opera | Verified layout at 390px and 1440px, keyboard focus, input labels and autofill attributes, required and malformed input feedback before any login request, invalid-credential feedback from the real API, disabled submit during a delayed request, recovery from a browser-blocked login request, Profile redirects for both roles, and navigation to and from registration. Inspected both viewport captures. No uncaught page exceptions were observed. The check used synthetic accounts and temporary SQLite data. |
| `dotnet test --no-build -m:1` | All 72 existing xUnit cases passed with zero skips. |
| `git diff --check` | Whitespace checks passed. |

Human implementation review is pending. No commit was created.

## Create an employee account redesign · December 3, 2026

The user approved implementing the final Stitch screen on `ui-redesign` for FR-01, FR-08, and FR-09. Codex adapted one responsive registration template. Registration and Sign in now share the centered authentication card and secondary link styles. The new view preserves the existing field names, required and length checks, autofill attributes, password guidance, API error messages, and redirect to Sign in. The existing submitting signal displays “Creating account…” during a request. The backend still assigns the Employee role and initial 20-day allowance under BR-01 and BR-02.

| Check | Observed result |
| --- | --- |
| Isolated Opera workflow against the baseline | Reached registration from Sign in and failed as expected because the redesigned heading was absent. |
| `npm run build --prefix web -- --configuration production` | Angular production build passed. |
| `node --test web/tests/leave-display.test.ts` | Both existing frontend tests passed with the existing Node module-type warning. |
| Both API hosts, Angular production bundle, and headless Opera | Verified registration at 390px and 1440px without horizontal scrolling. Checked labels, autofill attributes, keyboard focus, blank and short-password validation, server rejection of a weak password and a duplicate email, disabled submit during a delayed request, and recovery from a browser-blocked request. A new account returned to Sign in, landed on the Employee profile after login, and showed an empty leave list with 20 business days remaining. Reran the existing Sign in browser checks after sharing the layout styles. Inspected both registration viewport captures. No uncaught page exceptions were observed. The checks used synthetic accounts and temporary SQLite data. |
| `dotnet test --no-build -m:1` | All 72 existing xUnit cases passed with zero skips. |
| `git diff --check` | Whitespace checks passed. |

All seven approved screen designs are implemented on the branch. Human review of this slice is pending. No commit was created.

## Demo test cleanup · December 3, 2026

The user approved the test cleanup for demo preparation. Codex worked on `main` after the UI redesign merge. The first pass removed the demo seed and development OpenAPI cases and dropped the health assertions. The user then requested removal of the entire OpenAPI test file, including the production route check, and restoration of the original host smoke tests. The final suite covers both health endpoints, shared SQLite configuration, registration, authorization, ownership, leave decisions, and balance updates, including concurrent approval and rollback.

| Check | Observed result |
| --- | --- |
| `dotnet test --no-build -m:1` before and after cleanup | All 72 baseline tests, 65 tests after the first pass, and 64 tests after the final adjustment passed with zero skips. The sandbox blocked the test runner’s loopback socket on the first attempt. The completed runs used authorized loopback access. |
| `dotnet build --no-restore --disable-build-servers -p:UseSharedCompilation=false -m:1` | Build passed with zero warnings and zero errors. |
| `node --test web/tests/leave-display.test.ts` | Both tests passed with the existing Node module-type warning. |
| `npm run build --prefix web -- --configuration production` | Angular production build passed. |

Demo seeding and reseeding and the development OpenAPI URLs are pending checks for the interview rehearsal. Human review of this slice is pending.

## Informal user story · December 3, 2026

The user approved moving the business context and employee and manager stories to `INFORMAL_USER_STORY.md`. Codex moved the text verbatim, linked it from the requirements, and added a plain-language example of a leave request and its effect on the employee’s balance. A comparison verified the moved text, link target, and exact wording of the formal baseline. `git diff --check` passed. Human review is pending.

At the user’s request, Codex replaced the example with business rules grouped by responsibilities, allowance, request details, and decisions. It replaced the Markdown link in the requirements with a plain filename reference. Verification confirmed that the story is a regular file, the formal baseline is unchanged, and Git tracks no symbolic links. `git diff --check` passed. Human review is pending.

## AI development overview · December 3, 2026

The user approved a shorter overview and chose initial scaffolding and requirements-driven slices as the examples. Codex preserved the previous chronology in this log, wrote the overview using the recorded S0 and S4 evidence, and linked the overview and business story from the README. A checksum confirmed the original chronology was preserved. Local Markdown links and heading anchors were checked, and `git diff --check` passed. This slice changed documentation only. Human review is pending.

The user asked to restore the Markdown link from the requirements to the informal user story. Codex restored it and verified that it points to a regular file. `git diff --check` passed. Human review is pending.

## Reviewer setup and verification · December 3, 2026

The user approved a reviewer-first README, easy setup, start and test commands, a fixed local demo password, and manual instructions for Bash, Zsh and PowerShell. Codex added the Node launcher without new dependencies. Setup generates a local signing key, builds both hosts, applies the shared SQLite migrations through Auth.Api, runs the explicit demo seeder, and installs the Angular dependencies. The demo command uses the fixed password to create synthetic accounts in Development. The transaction and re-seeding rules were preserved.

| Check | Observed result |
| --- | --- |
| `node scripts/review.mjs setup` in a clean temporary macOS copy with spaces in its path | The .NET build passed with zero warnings and errors, all four migrations applied, the demo seed completed, and the frontend dependencies installed. The first sandboxed attempt stalled during the build. The authorized retry completed. npm reported its install-script advisory. |
| `node scripts/review.mjs test` | All 64 xUnit tests and both frontend tests passed. Node reported the existing module-type warning. |
| `npm --prefix web run build -- --configuration production` | Angular production build passed. |
| `node scripts/review.mjs start` and headless Opera | Both API health and OpenAPI URLs worked. All three seeded users signed in. The checks verified employee registration, request creation, editing and withdrawal, manager approval and rejection, and employee authorization boundaries. The final balances were 18 for Alex and 20 for Sam. Layouts fit at 390 and 1440 pixels. No uncaught page exceptions were observed. The first browser attempt needed a correction to wait for a debuggable tab. A separate launcher check verified that Ctrl+C closed all three ports. |
| Manual Zsh setup, repeat setup, and production seed command | Manual build, migration, and seed passed. Rerunning setup preserved the signing key, password hashes, edited requests, decisions, and balances. Production rejected the demo seed before creating a database. |
| Repository audit | Local Markdown targets resolved. No symlinks or generated files were found among candidate changes. `git diff --check HEAD` passed. |

The launcher and Zsh instructions were exercised on macOS arm64. Windows PowerShell and Linux were not run. Human review is pending.

## Per-tab sign-in persistence · December 3, 2026

The user approved restoring sign-in after refresh while supporting separate employee and manager sessions in the same browser. Codex updated the Angular auth service to save the existing token and expiration in `sessionStorage`, remove invalid or expired values, clear the current tab on sign-out, and continue in memory if browser storage is blocked. Both APIs still enforce the 30-minute expiry and role authorization. The existing interceptor sends the token only to the configured API origins.

| Check | Observed result |
| --- | --- |
| Two-tab Opera check against the baseline | After each account reached its role-specific page, refreshing both tabs returned both to sign-in and failed the expected persistence check. |
| Same browser workflow with the update | Both tabs retained their roles after refresh. Employee sign-out left the manager signed in. Expired and malformed stored values were cleared on protected navigation. With storage blocked, sign-in worked in memory and refresh returned to sign-in. |
| `node scripts/review.mjs test` | All 64 backend tests and both frontend tests passed. Node reported the existing module-type warning. |
| `npm --prefix web run build -- --configuration production` and `git diff --check` | Angular production build and whitespace checks passed. |

Human review is pending.

## Technical review documentation · December 3, 2026

The user approved separate guides to how the project applies Clean Architecture and test-driven development. Codex checked the layer responsibilities against the source and project files and used the recorded S2 failures and passing rerun for the TDD example. The README now points to both guides and the existing AI-assisted development overview. Verification checked all 18 local links across the README and the two guides, the directory tree, all seven direct project references in the diagram, and the S2 evidence. `git diff --check` passed. Human review is pending.
