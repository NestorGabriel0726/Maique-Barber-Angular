import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { Login } from './login/login/login';
import { Home } from './componentes/home/home';
import { AgendamentoComponent } from './agendamento/agendamento';
import { AuthService } from './login/auth.service';

const apenasLogado: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (auth.isLogado()) return true;
  return router.createUrlTree(['/login']);
};

const apenasCliente: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (auth.isLogado() && auth.isCliente()) return true;
  if (auth.isBarbeiro()) return router.createUrlTree(['/dashboard']);
  return router.createUrlTree(['/login']);
};

const apenasBarbeiro: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (auth.isLogado() && auth.isBarbeiro()) return true;
  if (auth.isCliente()) return router.createUrlTree(['/agendamento']);
  return router.createUrlTree(['/login']);
};

export const routes: Routes = [
  { path: '', component: Home, pathMatch: 'full' },
  { path: 'login', component: Login },
  { path: 'ativar-convite', loadComponent: () => import('./login/ativar-convite').then(m => m.AtivarConvite) },
  { path: 'agendamento', component: AgendamentoComponent, canActivate: [apenasLogado, apenasCliente] },
  { path: 'dashboard', loadComponent: () => import('./dashboard/dashboard').then(m => m.DashboardComponent), canActivate: [apenasLogado, apenasBarbeiro] },
  { path: '**', redirectTo: '' }
];
