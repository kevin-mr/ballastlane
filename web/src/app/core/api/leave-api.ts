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
  businessDays: number;
  status: 'Pending' | 'Approved' | 'Rejected';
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
}
