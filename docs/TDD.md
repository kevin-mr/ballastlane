# Test-driven development in this project

We developed the application in small slices. Each slice identified the functional requirements and business rules it covered and turned them into observable acceptance criteria before implementation. [Implementation plan](IMPLEMENTATION-PLAN.md#workflow)

## Red, green, and refactor

1. **Red.** Write focused tests for the expected behavior and run them against the previous slice where feasible. Check that a failure reflects the missing behavior.
2. **Green.** Implement the behavior and rerun the same tests. Keep the assertions tied to the original acceptance criteria.
3. **Refactor.** Simplify the implementation where appropriate, then rerun the relevant tests and builds. Record the observed failures, passing runs, and corrections in the development log.

In the create-and-read slice (S2), three HTTP tests were written before the new leave endpoints. The previous slice returned `404` where the tests expected a successful creation or a forbidden response. The same tests passed after the routes, authorization, and SQLite persistence were added. [Recorded S2 results](AI-DEVELOPMENT-LOG.md#s2-create-and-read-leave-requests--december-2-2026)

## Where the tests fit

- **Domain unit tests** check business rules such as date validation, weekday counts, and request state transitions. [Domain tests](../tests/Domain.Tests)
- **Controller and HTTP tests** check response mapping, access controls, and leave operations through the API. The persistence and concurrency cases use SQLite and assert the saved state as well as the HTTP response. [API tests](../tests/Api.Tests) · [Infrastructure tests](../tests/Infrastructure.Tests)
- **Frontend tests** cover date display and selection of the next approved leave. The development log also records browser checks for the Angular workflows. [Frontend tests](../web/tests) · [Development log](AI-DEVELOPMENT-LOG.md)

Run the current suites with `node scripts/review.mjs test`. [Test commands](../README.md#run-the-tests)
