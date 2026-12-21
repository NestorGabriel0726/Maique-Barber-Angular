import { Component, computed, Inject, PLATFORM_ID, signal } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';

import { Header } from './header/header';
import { Home } from './componentes/home/home';
import { Servicos } from './componentes/servicos/servicos';
import { Sobre } from './componentes/sobre/sobre';
import { Galeria } from './componentes/galeria/galeria';
import { Depoimentos } from './componentes/depoimentos/depoimentos';
import { Contato } from './componentes/contato/contato';
import { Footer } from './footer/footer';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    CommonModule,
    RouterOutlet,
    Header,
    Home,
    Servicos,
    Sobre,
    Galeria,
    Depoimentos,
    Contato,
    Footer
  ],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  private readonly url = signal('');

  readonly isRotaAuxiliar = computed(() => {
    const rota = this.url().split(/[?#]/, 1)[0].replace(/\/$/, '');
    return ['/login', '/agendamento', '/dashboard', '/minha-conta', '/recuperar-senha',
      '/redefinir-senha', '/confirmar-email', '/ativar-convite'].includes(rota);
  });

  constructor(
    private router: Router,
    @Inject(PLATFORM_ID) platformId: Object
  ) {
    this.url.set(this.router.url || '');
    if (isPlatformBrowser(platformId)) {
      this.router.events
        .pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
        .subscribe(e => this.url.set(e.urlAfterRedirects));
    }
  }
}
