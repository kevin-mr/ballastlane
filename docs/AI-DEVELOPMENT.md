# How we used AI on this project

We used OpenAI Codex to inspect the repository, propose implementation plans, write code and tests, and run verification. The project owner approved the scope of each slice before implementation and kept responsibility for reviewing the changes and deciding when to commit. Each plan started with the agreed requirements and technical design, then identified the acceptance checks for that slice.

## Initial setup

The first prompt asked Codex to inspect the repository and installed tools and plan only the foundation (S0). The plan covered .NET and Angular compatibility, project dependencies, how the two API hosts would share a SQLite file, and where database migrations would run.

After approval, Codex scaffolded the .NET solution, two API hosts, xUnit projects, and the Angular app with Tailwind. It ran the .NET and Angular builds and verified that both API hosts opened the same SQLite file when launched from separate working directories. [Foundation evidence](AI-DEVELOPMENT-LOG.md#s0-foundation--december-1-2026)

## From requirements to working features

Each slice tied a user-facing feature to its functional requirements (FR) and business rules (BR). Codex proposed acceptance tests, ran them against the current code before implementation where feasible, then implemented the feature and reran the tests. The log records the outcomes and corrections.

For the manager review slice (S4), FR-06 and FR-07 called for managers to review requests and approve or reject them. BR-07 through BR-10 governed balance checks, request status, access, and concurrent decisions. Codex started with HTTP tests for review and decisions, then implemented the workflow across the API and Angular UI. Approval records the decision and deducts the balance in one SQLite transaction. An integration test submitted concurrent approvals for 15-day and 10-day requests against a 20-day balance and verified the saved requests and balance. Exactly one request was approved. [Manager review evidence](AI-DEVELOPMENT-LOG.md#s4-manager-review-and-decisions--december-2-2026)

## UI design and verification

Stitch supplied desktop and mobile design references. Codex adapted them into Angular using the existing forms and APIs, then ran browser checks for employee and manager workflows at both screen sizes. The detailed log includes the prompts, test results, and corrections from scaffolding through delivery. [Detailed development log](AI-DEVELOPMENT-LOG.md)
