import { RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  { path: 'login', renderMode: RenderMode.Client },
  { path: 'minha-conta', renderMode: RenderMode.Client },
  { path: 'recuperar-senha', renderMode: RenderMode.Client },
  { path: 'redefinir-senha', renderMode: RenderMode.Client },
  { path: 'confirmar-email', renderMode: RenderMode.Client },
  { path: 'ativar-convite', renderMode: RenderMode.Client },
  { path: 'agendamento', renderMode: RenderMode.Client },
  { path: 'dashboard', renderMode: RenderMode.Client },
  { path: '**', renderMode: RenderMode.Prerender }
];
