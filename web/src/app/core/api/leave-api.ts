import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';

export interface CreateLeaveRequest {
  startDate: string;
  endDate: string;
  reason: string;
}

export interface LeaveRequest extends CreateLeaveRequest {
  id: string;
  version: number;
  businessDays: number;
  status: 'Pending' | 'Approved' | 'Rejected';
  reviewedAt: string | null;
  employeeName: string | null;
  employeeEmail: string | null;
}

@Injectable({ providedIn: 'root' })
export class LeaveApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.leaveApiBaseUrl + '/api';

  balance() {
    return this.http.get<{ remainingDays: number }>(this.baseUrl + '/leave-balance');
  }

  list() {
    return this.http.get<LeaveRequest[]>(this.baseUrl + '/leave-requests');
  }

  detail(id: string) {
    return this.http.get<LeaveRequest>(this.baseUrl + '/leave-requests/' + encodeURIComponent(id));
  }

  create(request: CreateLeaveRequest) {
    return this.http.post<LeaveRequest>(this.baseUrl + '/leave-requests', request);
  }

  edit(id: string, version: number, request: CreateLeaveRequest) {
    return this.http.put<LeaveRequest>(this.baseUrl + '/leave-requests/' + encodeURIComponent(id),
      request, { params: { version } });
  }

  withdraw(id: string, version: number) {
    return this.http.delete<void>(this.baseUrl + '/leave-requests/' + encodeURIComponent(id), {
      params: { version },
    });
  }

  decide(id: string, version: number, decision: 'approve' | 'reject') {
    return this.http.post<LeaveRequest>(
      this.baseUrl + '/leave-requests/' + encodeURIComponent(id) + '/' + decision,
      null,
      { params: { version } },
    );
  }
}
