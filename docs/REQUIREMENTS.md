# Employee Leave Management System — Requirements

Status: Finalized MVP baseline.

## Business context and informal user story

A small company needs a central way to manage employee time-off requests instead of relying on scattered messages and manual balance tracking.

As an employee, I want to submit, edit, withdraw and track my leave requests and see my remaining allowance, so that I can plan my time off. As a manager, I want to review pending requests and approve or reject them, so that leave decisions and balances are recorded consistently.

## MVP scope and functional requirements

| ID    | Requirement                   | Acceptance criteria                                                                                                                |
| ----- | ----------------------------- | ---------------------------------------------------------------------------------------------------------------------------------- |
| FR-01 | Register and log in           | Registration creates an employee; valid credentials authenticate; invalid credentials fail.                                        |
| FR-02 | View own requests and balance | Employee sees only their own records and remaining allowance.                                                                      |
| FR-03 | Create request                | Valid dates and reason produce a pending request.                                                                                  |
| FR-04 | Edit request                  | Owner can edit a pending request; all creation validations apply again.                                                            |
| FR-05 | Delete request                | Owner can delete a pending request; finalized requests cannot be deleted.                                                          |
| FR-06 | Review requests               | Manager can list and inspect employee requests.                                                                                    |
| FR-07 | Decide request                | Manager approves or rejects a pending request; approval deducts allowance atomically.                                              |
| FR-08 | Public and protected API      | Public authentication endpoints and a public informational endpoint; protected identity and leave endpoints enforce authorization. |
| FR-09 | Demo and UI                   | Responsive UI supports the above workflows; seeded employees, manager and requests; documented demo credentials.                   |

## Business rules

- BR-01: Public registration always creates an Employee. Manager accounts are seeded; no self-assigned privileges.
- BR-02: Annual leave only; each employee starts with 20 days for this demo. No accrual or yearly reset.
- BR-03: Use date-only values; start must be today or later on creation/edit, end must be on or after start. Today is based on a configured business timezone (America/La_Paz).
- BR-04: Count inclusive business days (Monday–Friday); public holidays are not excluded. Reject requests containing zero business days. Weekend start/end dates are allowed if the interval contains at least one business day. Requests must remain within the current calendar year. These are simplified demo policies.
- BR-05: Reason is required, trimmed, maximum 500 characters.
- BR-06: Pending or approved requests for the same employee cannot overlap, including boundary dates (calendar interval overlap, even on weekends); exclude the current request when editing. Rejected requests do not block dates.
- BR-07: Requested days cannot exceed remaining balance at creation/edit; pending requests do not reserve balance. Recheck at approval.
- BR-08: Pending is the initial status. Only Pending -> Approved or Pending -> Rejected is allowed. Finalized requests are immutable. Pending deletion is the withdrawal mechanism.
- BR-09: Employees can access only their own requests. Managers review all employee requests in this simplified single-team model; manager accounts do not submit requests.
- BR-10: Approval updates request and balance atomically; concurrent decisions must not double-deduct or overspend. Rejection and pending deletion do not change balance.

## Acceptance examples

- Friday through Monday counts as two days; Monday through Friday counts as five; Saturday through Sunday is invalid.
- With 20 days available, two non-overlapping pending requests of 15 and 10 days may coexist. Approving the first leaves five days; approval of the second must fail without changing either balance or status.
- Concurrent approval attempts must preserve a non-negative balance and deduct each approved request exactly once.
- Editing a request excludes itself from overlap checks and recalculates business days.

## Out of scope

Payroll, multiple leave types, holidays/workday calendars, accrual, carryover, organizational hierarchy, notifications, attachments, approved leave cancellation, refresh tokens, deployment and advanced reporting.

## Quality and delivery

Clean Architecture; ASP.NET MVC/Web API; data access and independent business logic; unit tests for data access, business logic and API endpoints; TDD; responsive frontend; README and seeded demo credentials. Public GitHub repository, no symlinks or unrelated files. Submit by December 3, 2026, 2 PM Bolivia time; keep public for at least 12 hours after submission.
