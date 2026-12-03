# Technical design — finalized MVP baseline

## Stack and rationale

- .NET 10 LTS / C# / ASP.NET Core MVC controller-based Web API: assessment-aligned, mature tooling and typed HTTP contracts.
- Two API hosts (Leave.Api and Auth.Api): Shared application/infrastructure and database; not independent microservices.
- EF Core with SQLite: relational constraints, transactions, migrations and easy local setup. SQLite write concurrency is limited; appropriate for a small demo.
- ASP.NET Core Identity handles passwords and user management. Both APIs validate bearer tokens using shared issuer, audience, and local signing settings. Access tokens expire after 30 minutes. The frontend uses tab-scoped `sessionStorage` to restore sign-in after a refresh.
- Angular + TypeScript + Angular CLI: structured component-based SPA with built-in dependency injection, routing, reactive forms and HttpClient. Use standalone components, feature-based organization, services and local signals where useful; no NgRx required.
- Tailwind CSS: utility-first styling for simple responsive layouts, reducing custom CSS and avoiding a UI component library. Trade-off: long utility lists can reduce template readability; prefer semantic markup and small custom CSS rules when clearer.
- xUnit, test doubles and SQLite relational tests: isolate business rules and controller behavior, verify persistence against actual database semantics. Add focused HTTP integration tests for authorization and approval concurrency.
- OpenAPI: discoverable HTTP contracts and convenient demonstration.

## Architecture

Domain: LeaveRequest, LeaveStatus, inclusive Monday–Friday leave-day calculation (no holiday calendar; reject zero-day intervals) and state transitions. No framework dependencies.
Application: use cases, authorization/ownership checks, repository and identity abstractions, clock abstraction, DTOs and orchestration.
Infrastructure: EF Core mappings, SQLite repositories, Identity, JWT issuance and transaction/concurrency implementation.
Presentation: Auth.Api and Leave.Api MVC controllers, request/response mapping, authentication middleware and dependency composition.
Frontend: Angular SPA consuming both APIs. Use route guards for navigation UX, an HTTP interceptor for bearer tokens restricted to the configured API origins, and backend authorization as the security boundary.

Compile-time dependencies: Application -> Domain; Infrastructure -> Application and Domain; API hosts -> Application and Infrastructure (composition root only). Domain depends on none of the outer layers.

## Persistence

User: Identity user ID, name, email, password hash, role membership, remaining leave days (employee only).
LeaveRequest: ID, employee ID, start date, end date, reason, status, created timestamp, reviewer ID, reviewed timestamp and concurrency token. Foreign keys enforce relationships. Use a transaction and conditional updates or equivalent concurrency safeguards for approval and balance changes; verify with relational tests. Coordinate schema initialization through a single migration owner.

## API surface

Auth.Api: POST /api/auth/register, POST /api/auth/login, GET /api/auth/me (protected), GET /api/auth/public (public).
Leave.Api: GET/POST /api/leave-requests, GET/PUT/DELETE /api/leave-requests/{id}, POST /api/leave-requests/{id}/approve, POST /api/leave-requests/{id}/reject, GET /api/leave-balance. Manager list is role-filtered; employee list is ownership-filtered. Use 201 for creation, 204 for deletion, 400 validation, 401 unauthenticated, 403 forbidden, 404 missing or concealed resources, 409 state/concurrency conflicts.

## Frontend organization

Use core/auth and core/api for authentication and HTTP services; features/auth, features/employee and features/manager for pages and forms; shared for reusable UI. Configure both API base URLs and explicit development CORS origins. Use reactive forms for validation and accessible responsive layouts. The auth service restores the token and expiry from the current tab and clears them on sign-out or when it encounters an expired session. It falls back to memory if the browser blocks storage. JavaScript on the app's origin can read the stored token. The APIs enforce access independently of route guards.

## Testing and trade-offs

Test weekday/weekend boundaries, zero-business-day requests, inclusive counting, date boundaries, overlap, ownership, state transitions, balance, duplicate and concurrent approval, persistence and endpoint responses. Use TDD in small vertical slices. No CQRS framework, generic repository, microservices, message bus or Docker requirement unless justified. The shared database and two hosts simplify the demo but couple deployment and schema. Keep a single documented setup procedure.
