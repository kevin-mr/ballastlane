# Business context and informal user story

A small company needs a central way to manage employee time-off requests instead of relying on scattered messages and manual balance tracking.

As an employee, I want to submit, edit, withdraw and track my leave requests and see my remaining allowance, so that I can plan my time off. As a manager, I want to review pending requests and approve or reject them, so that leave decisions and balances are recorded consistently.

## Business rules

### Employee and manager responsibilities

- Employees can submit requests and see only their own requests and remaining balance. Managers review requests across the team. Only employees submit leave requests.
- Anyone who signs up receives an employee account. Manager accounts are set up in advance.

### Annual leave allowance

- Each employee starts with 20 business days of annual leave. The allowance is fixed, with no accrual or annual reset.
- A new or edited request must fit within the employee’s remaining balance. Pending requests leave the full remaining balance available. The manager can approve a request only if enough days are still available at the time of approval.

### Request dates and reasons

- A request starts today or later, using the local date in La Paz, Bolivia. The end date must be on or after the start date, and both dates must fall in the current calendar year.
- The leave count includes every Monday through Friday in the requested period, including public holidays that fall on those weekdays. A request may start or end on a weekend if it includes at least one business day.
- Each request needs a reason of up to 500 characters, excluding spaces at the beginning and end.
- Requests for the same employee cannot share a calendar date with another pending or approved request, even on a weekend. Dates from rejected requests become available again.

### Review and decisions

- Each request starts as pending. The employee can edit or withdraw it while it is pending. The same rules apply to new and edited requests.
- A manager can approve or reject a pending request. Either decision is final. Only approval reduces the balance, and each approved request is deducted once.
