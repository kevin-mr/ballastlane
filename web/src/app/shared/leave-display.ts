import type { LeaveRequest } from '../core/api/leave-api';

const fullDate = new Intl.DateTimeFormat('en-US', {
  timeZone: 'UTC', month: 'short', day: 'numeric', year: 'numeric',
});
const shortDate = new Intl.DateTimeFormat('en-US', {
  timeZone: 'UTC', month: 'short', day: 'numeric',
});
const weekdayDate = new Intl.DateTimeFormat('en-US', {
  timeZone: 'UTC', weekday: 'short', month: 'short', day: 'numeric',
});
const businessDate = new Intl.DateTimeFormat('en-CA', {
  timeZone: 'America/La_Paz', dateStyle: 'short',
});

export function formatLeaveDates(startDate: string, endDate: string, upcoming = false): string {
  // Date-only API values parse as UTC. Format in UTC to keep the same calendar day for every viewer.
  const start = new Date(startDate);
  if (startDate === endDate) {
    return (upcoming ? weekdayDate : fullDate).format(start);
  }

  return (upcoming ? shortDate : fullDate).formatRange(start, new Date(endDate)).replace(/\s*–\s*/g, '–');
}

export function findNextApprovedLeave(requests: LeaveRequest[], now = new Date()): LeaveRequest | null {
  const today = businessDate.format(now);
  let next: LeaveRequest | null = null;

  for (const request of requests) {
    if (request.status === 'Approved' && request.startDate >= today &&
        (next === null || request.startDate < next.startDate)) {
      next = request;
    }
  }

  return next;
}
