import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { employeeGuard, managerGuard } from './core/auth/role.guard';
import { Login } from './features/auth/login';
import { Profile } from './features/auth/profile';
import { Register } from './features/auth/register';
import { LeaveDashboard } from './features/employee/leave-dashboard';
import { LeaveDetail } from './features/employee/leave-detail';
import { ReviewDetail } from './features/manager/review-detail';
import { ReviewList } from './features/manager/review-list';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  { path: 'profile', component: Profile, canActivate: [authGuard] },
  { path: 'leave-requests', component: LeaveDashboard, canActivate: [employeeGuard] },
  { path: 'leave-requests/:id', component: LeaveDetail, canActivate: [employeeGuard] },
  { path: 'manager/leave-requests', component: ReviewList, canActivate: [managerGuard] },
  { path: 'manager/leave-requests/:id', component: ReviewDetail, canActivate: [managerGuard] },
  { path: '**', redirectTo: 'login' },
];
