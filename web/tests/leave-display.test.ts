import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { LeaveRequest } from '../src/app/core/api/leave-api.ts';
import { findNextApprovedLeave, formatLeaveDates } from '../src/app/shared/leave-display.ts';

test('formats date-only values without repeating a single date or shifting time zones', () => {
  assert.equal(formatLeaveDates('2026-12-04', '2026-12-07'), 'Dec 4–7, 2026');
  assert.equal(formatLeaveDates('2026-12-14', '2026-12-14'), 'Dec 14, 2026');
  assert.equal(formatLeaveDates('2026-11-30', '2026-12-02'), 'Nov 30–Dec 2, 2026');
  assert.equal(formatLeaveDates('2026-12-14', '2026-12-14', true), 'Mon, Dec 14');
});

test('finds the earliest approved start on or after today in La Paz', () => {
  const request = (startDate: string, status: LeaveRequest['status']): LeaveRequest => ({
    id: startDate,
    startDate,
    endDate: startDate,
    reason: 'Time off',
    businessDays: 1,
    status,
    version: 1,
    reviewedAt: null,
    employeeName: null,
    employeeEmail: null,
  });
  const today = request('2026-12-03', 'Approved');
  const upcoming = request('2026-12-14', 'Approved');
  const requests = [upcoming, request('2026-12-04', 'Pending'), today, request('2026-12-02', 'Approved')];

  assert.equal(findNextApprovedLeave(requests, new Date('2026-12-04T02:00:00Z')), today);
  assert.equal(findNextApprovedLeave(requests, new Date('2026-12-04T04:00:00Z')), upcoming);
  assert.equal(findNextApprovedLeave(requests, new Date('2026-12-15T04:00:00Z')), null);
});
