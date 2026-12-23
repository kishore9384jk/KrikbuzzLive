import { Routes } from '@angular/router';
import { adminGuard } from './services/auth.service';
export const routes: Routes = [
  { path: '', pathMatch:'full', redirectTo:'matches/demo' },
  { path:'matches', loadComponent: () => import('./pages/matches/matches.page').then(m=>m.MatchesPage) },
  { path:'matches/:id', loadComponent: () => import('./pages/match/match.page').then(m=>m.MatchPage) },
  { path:'login', loadComponent: () => import('./pages/auth/auth.page').then(m=>m.AuthPage) },
  { path:'signup', loadComponent: () => import('./pages/auth/auth.page').then(m=>m.AuthPage) },
  { path:'admin', canActivate:[adminGuard], loadComponent: () => import('./pages/admin/admin.page').then(m=>m.AdminPage) },
  { path:'**', redirectTo:'matches' }
];
