# AI coding agent instructions

## Source of truth

Read docs/REQUIREMENTS.md, docs/TECHNICAL-DESIGN.md and docs/IMPLEMENTATION-PLAN.md before changes. Work on one approved slice at a time. If requirements conflict or are ambiguous, identify the issue and ask before changing the baseline. Do not silently expand scope.

## Architecture and conventions

.NET 10 LTS, C#, ASP.NET Core MVC controllers, two API hosts sharing Domain/Application/Infrastructure and SQLite, EF Core, Identity, JWT, Angular/TypeScript, xUnit. Domain has no framework dependencies; Application depends on Domain; Infrastructure implements application abstractions; API hosts compose dependencies and map HTTP contracts. Keep controllers thin. Use explicit DTOs, async I/O and cancellation where appropriate. Follow existing naming and formatting. Prefer simple use-case services and focused repository interfaces; no generic repository, CQRS framework, microservices, NgRx or unnecessary packages.

## Simplicity, readability and explainability (mandatory)

Write code as a pragmatic engineer would write it manually. The engineer must be able to understand and explain every line during the technical interview. Prefer the simplest correct implementation that meets the approved requirements.

- Implement only necessary behavior. No speculative extensibility, premature optimization, unnecessary design patterns, layers, wrappers or dependencies.
- Prefer descriptive names, explicit control flow, straightforward expressions and cohesive methods. Avoid clever syntax, deeply nested expressions, complex LINQ chains and needless indirection. Use modern language features when they improve clarity.
- Introduce abstractions only at meaningful architectural boundaries or when they solve a concrete problem. Do not create an interface for every class or extract helpers merely to shorten methods. Prefer existing framework capabilities.
- Keep business rules easy to locate and follow. Avoid duplication where consolidation genuinely improves clarity; do not force unrelated logic into shared abstractions.
- Use comments to explain non-obvious decisions and constraints, not obvious statements. Keep tests readable and focused on behavior.
- Preserve Clean Architecture, security, validation, atomicity, concurrency safeguards and testability. Necessary complexity must be justified, not removed for brevity.
- Before finishing a slice, review generated code for unnecessary complexity, dead code and boilerplate. Simplify where possible and explain any remaining non-obvious implementation choices. Do not claim human understanding or approval until confirmed.

## Angular UI and Tailwind CSS

Use Angular standalone components, semantic HTML, reactive forms and Tailwind CSS for straightforward responsive styling. Configure a stable Tailwind version compatible with the selected Angular tooling during S0; commit the npm lockfile.

- Prefer simple, readable utility classes and minimal DOM nesting. Keep templates focused on rendering and simple bindings; put nontrivial logic in TypeScript.
- Use a consistent spacing, typography and color palette. Avoid excessive utility chains, arbitrary values, unnecessary wrappers, decorative effects and complicated responsive variants.
- Use small custom CSS rules when they are clearer than utility classes. Do not force all styling into Tailwind or create abstractions solely to hide class lists.
- Extract reusable components only for meaningful repeated UI or behavior. Avoid additional UI kits and state management libraries unless explicitly justified and approved.
- Preserve accessible labels, keyboard interaction, focus indicators, validation feedback and responsive behavior.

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
