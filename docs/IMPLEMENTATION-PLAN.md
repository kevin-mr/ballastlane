# Implementation plan

Status: proposed execution baseline; no implementation or verification claimed.
Sources: REQUIREMENTS.md and TECHNICAL-DESIGN.md. Deadline: 2026-12-03 14:00 Bolivia time.

## Workflow

Use small vertical slices after a minimal foundation. For each slice: inspect existing code and requirements, propose a plan, agree acceptance tests, run failing tests (red), implement minimal behavior (green), refactor, run relevant tests and builds, review diff, record actual AI assistance, and commit reviewed changes. Record commands and results; never fabricate red/green evidence.

## Ordered slices

| Slice                | Scope and traceability                                                                                                                                                         | Exit criteria                                                                                                                                                                                      |
| -------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| S0 Foundation        | .NET 10 solution, Domain/Application/Infrastructure, two controller API hosts, xUnit projects, Angular standalone workspace with Tailwind CSS, SQLite configuration, gitignore | SDK and Angular/Node compatibility checked; both hosts and frontend build; Tailwind styling smoke check passes; test runner works; one migration owner; same absolute database path for both hosts |
| S1 Authentication    | FR-01, FR-08, BR-01/02; Identity registration/login, JWT validation in both hosts, seeded manager, public/me endpoints, Angular auth forms and interceptor                     | Employee-only registration, initial 20 days, invalid credentials rejected, protected endpoints reject missing/invalid tokens, manager login works; no secrets committed                            |
| S2 Create and read   | FR-02/03, BR-03–07/09; domain dates and duration, repository, employee list/detail/balance, Angular dashboard and create form                                                  | Weekday count and timezone boundaries tested; zero-day, invalid reason, overlap and insufficient balance rejected; owner isolation; valid creation returns 201                                     |
| S3 Edit and withdraw | FR-04/05, BR-03–09                                                                                                                                                             | Pending owner edits revalidate and exclude self from overlap; pending deletion returns 204; finalized and foreign requests protected; UI supports both operations                                  |
| S4 Manager decisions | FR-06/07, BR-07–10                                                                                                                                                             | Manager list/detail and approve/reject UI; approval atomically deducts balance; rejection does not; duplicate and competing approvals tested against SQLite; employee cannot decide                |
| S5 Delivery          | FR-09 and assessment quality constraints                                                                                                                                       | Seeded demo accounts/requests, responsive UI, README, actual AI evidence, clean clone setup, all builds/tests, manual employee/manager demo, public repo without symlinks or unrelated files       |

## Technical verification details

- S0: choose supported Angular/Node and compatible Tailwind versions, verify utility styling and pin lockfile; verify installed SDK; define explicit dev origins, JWT issuer/audience and local secret setup. Avoid separate database files caused by relative paths. Only one host or explicit setup command applies migrations and seeds before both hosts run.
- S1: Identity password hashing; no client-supplied role or allowance; validate signature, issuer, audience and expiry; restrict interceptor to API origins. Test 401/403 and public endpoint access.
- S2: DateOnly and injected business clock for America/La_Paz; inclusive Monday–Friday; no holidays; current-year restriction; trimmed reason <=500; overlap uses inclusive calendar intervals; pending/approved block, rejected does not. Test exact boundaries and balance. Protect overlapping concurrent creates/edits with transactional validation or equivalent SQLite-safe mechanism; document conflict behavior.
- S3: enforce ownership and pending status server-side; do not allow arbitrary status/employee fields in update DTOs; test stale updates and delete/decision races.
- S4: use transaction and conditional writes or equivalent concurrency control for both request and employee balance. Test same request twice and different requests competing for balance using independent contexts and a shared temporary SQLite database. Assert final persisted state, not just response codes. Handle SQLite contention explicitly; no blind retries that duplicate effects.
- S5: verify both API hosts, Angular production build, dotnet test, seeded credentials, browser console, README from fresh clone; inspect tracked files for secrets, generated artifacts and symlinks (Git mode 120000). Document limitations honestly.

## Definition of done

Acceptance criteria met; relevant tests actually executed; architecture boundaries preserved; authorization enforced server-side; no unrelated changes or secrets; documentation updated; actual AI decisions recorded; human review before commit. If a check cannot run, record the blocker and do not mark it passed.
