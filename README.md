# Employee Leave Management

A small company uses this app to handle time off in one place. Employees can submit, edit, withdraw, and track their own requests and see their remaining annual leave. Managers can review requests across the team and approve or reject them. Approval deducts the requested business days from the employee's balance.

- [Business context and informal user story](docs/INFORMAL_USER_STORY.md)

## Quick start

Install the .NET 10 SDK specified in [global.json](global.json) and Node.js 26 with npm. Check that `dotnet --version`, `node --version`, and `npm --version` work from the checkout.

Run these commands from the repository root in Bash, Zsh, or PowerShell.

```sh
node scripts/review.mjs setup
node scripts/review.mjs start
```

Setup builds the .NET solution, applies migrations to a local SQLite file, creates demo accounts and requests, and installs the frontend dependencies. Start runs both APIs and Angular. When Angular is ready, open [http://localhost:4200](http://localhost:4200). Press Ctrl+C in the terminal to stop all three services.

The app uses ports 4200, 5100, and 5200. If setup or startup fails, follow the [manual setup and troubleshooting guide](docs/LOCAL-SETUP.md).

## Demo accounts

Use the password `LeaveDemo2026!` for all three accounts in a fresh demo database.

| Role | Email | Starting data |
| --- | --- | --- |
| Manager | `manager@example.test` | Can review both employees' requests |
| Employee | `alex.employee@example.test` | 19 days left, one approved request, one pending request |
| Employee | `sam.employee@example.test` | 20 days left, one rejected request, one pending request |

These are local demo credentials. Setup can be rerun and preserves existing passwords, balances, edits, decisions, and withdrawals. If you created the accounts with an earlier version, use their existing passwords or follow the reset instructions in the manual guide.

To use both roles during a review, open the app in two fresh tabs and sign in separately. Each tab keeps its own sign-in across page refreshes for up to 30 minutes from login.

## Run the tests

From the repository root, run both suites with one command. The app can be stopped while tests are running.

```sh
node scripts/review.mjs test
```

To run just the backend tests, use `dotnet test`. To run the frontend tests, use `npm --prefix web test` in Bash or Zsh, or `npm.cmd --prefix web test` on Windows.

The backend suite covers the leave rules, HTTP access controls, SQLite persistence, and competing approvals. The frontend suite checks date display and selection of the next approved leave.

## What to try

| Workflow | What to check |
| --- | --- |
| Register and sign in | Create an employee account. Its profile shows the Employee role, and **View my leave** starts with 20 business days and no requests. |
| Create a leave request | Choose dates in the current calendar year, starting today or later in La Paz. A Friday-to-Monday request counts as two days. A weekend-only request or a request overlapping pending or approved leave is rejected. A pending request leaves the balance at 20. |
| Edit and withdraw | Open a pending request, edit its reason or dates, and check that the detail reflects the change. Withdraw it and confirm it disappears from the list. |
| Approve and reject | Sign in as Alex and edit the reason on the seeded pending request. As manager, open **Review leave requests**, approve Alex's request, and reject Sam's. On a fresh demo, Alex sees 18 days remaining and Sam still sees 20. Both decided requests are read-only. |
| Check role boundaries | Employees see their own requests. The manager can review requests across the team. When calling the API directly, an employee's attempt to approve a request returns `403`, and reading another employee's request returns `404`. |

For API review, the development OpenAPI documents describe the routes for [authentication](http://localhost:5100/openapi/v1.json) and [leave management](http://localhost:5200/openapi/v1.json). The [formal requirements](docs/REQUIREMENTS.md) list the full acceptance criteria and business rules.

## Technical review

- [Clean Architecture](docs/CLEAN-ARCHITECTURE.md) describes the project structure, layer responsibilities, and dependency direction.
- [Test-driven development](docs/TDD.md) describes how we turned requirements into failing tests, implemented the behavior, and verified the result.

## GenAI exercise

We used OpenAI Codex to assist with implementation and testing. For details on how we used it, see the [AI development overview](docs/AI-DEVELOPMENT.md) · [AI development log](docs/AI-DEVELOPMENT-LOG.md)
