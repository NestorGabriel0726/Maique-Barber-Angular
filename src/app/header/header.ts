import { Component, HostListener, Inject, PLATFORM_ID } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { AuthService } from '../login/auth.service';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './header.html',
  styleUrl: './header.css'
})
export class Header {
  isMenuAberto = false;
  isLightMode = false;

  constructor(
    private authService: AuthService,
    private router: Router,
    @Inject(PLATFORM_ID) private platformId: Object
  ) {
    this.detectarTemaInicial();
  }

  detectarTemaInicial() {
    if (isPlatformBrowser(this.platformId)) {
      this.isLightMode = document.body.classList.contains('light-mode');
    }
  }

  toggleMenu() {
    this.isMenuAberto = !this.isMenuAberto;
  }

  fecharMenu() {
    this.isMenuAberto = false;
  }

  toggleTheme() {
    this.isLightMode = !this.isLightMode;
    if (isPlatformBrowser(this.platformId)) {
      document.body.classList.toggle('light-mode', this.isLightMode);
    }
  }

  estaLogado(): boolean {
    return this.authService.isLogado();
  }

  ehBarbeiro(): boolean {
    return this.authService.isBarbeiro();
  }

  destinoAcesso(): string {
    if (!this.estaLogado()) return '/login';
    return this.ehBarbeiro() ? '/dashboard' : '/agendamento';
  }

  logout() {
    this.fecharMenu();
    this.authService.logout();
    this.router.navigate(['/login']);
  }

  @HostListener('document:keydown.escape')
  fecharMenuComEscape() {
    this.fecharMenu();
  }
}
