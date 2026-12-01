# AI coding agent instructions

## Source of truth
Read docs/REQUIREMENTS.md, docs/TECHNICAL-DESIGN.md and docs/IMPLEMENTATION-PLAN.md before changes. Work on one approved slice at a time. If requirements conflict or are ambiguous, identify the issue and ask before changing the baseline. Do not silently expand scope.

## Architecture and conventions
.NET 10 LTS, C#, ASP.NET Core MVC controllers, two API hosts sharing Domain/Application/Infrastructure and SQLite, EF Core, Identity, JWT, Angular/TypeScript, xUnit. Domain has no framework dependencies; Application depends on Domain; Infrastructure implements application abstractions; API hosts compose dependencies and map HTTP contracts. Keep controllers thin. Use explicit DTOs, async I/O and cancellation where appropriate. Follow existing naming and formatting. Prefer simple use-case services and focused repository interfaces; no generic repository, CQRS framework, microservices, NgRx or unnecessary packages.

## Workflow
1. Inspect actual files and tools; summarize relevant requirements and existing behavior.
2. Propose a small plan, affected files, acceptance tests, risks and assumptions. Wait for approval before implementation if the user has not already approved the slice.
3. Write tests first; run and report actual failing results when feasible. Implement minimal code, rerun tests, refactor and review the diff.
4. Verify build and tests using actual commands; distinguish executed checks from proposed checks. Report blockers and remaining risks. Never invent outputs or claim completion without evidence.
5. Suggest a focused commit message; do not push, publish, or make destructive changes without explicit authorization. Update the AI development log with factual evidence and mark human review pending until confirmed.

## Security and correctness
Registration creates employees only; manager accounts seeded. Never trust client roles, ownership, balance or status. Enforce authorization in backend, validate JWTs in both hosts, restrict frontend token attachment to configured origins. Do not expose secrets or real employee data; use local configuration and demo-only credentials. Date rules and balance policy are in requirements. Use atomic approval and concurrency safeguards; test with actual SQLite semantics. Keep both hosts on the same database and one migration owner. Do not add symlinks or unrelated files. Do not weaken tests to make implementation pass.

## Verification and reporting
Report changed files, requirements covered, commands/results, security and concurrency review, assumptions and unresolved issues. Verify dependencies against installed versions or official documentation when needed. Use unit tests for business logic and controllers and relational/HTTP integration tests for persistence and authorization. Keep generated artifacts out of Git. Do not fabricate human approvals, AI mistakes, or test results.
