import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { environment } from '../../environments/environment';
import { DEMO_CREDENCIAIS } from './demo-data.service';

@Component({
  selector: 'app-demo-banner',
  standalone: true,
  imports: [CommonModule],
  template: `
    <aside class="demo-banner" *ngIf="ativo" role="status">
      <strong>Prévia de demonstração</strong>
      <span>Dados fictícios · nada é enviado a API ou banco reais.</span>
    </aside>
  `,
  styles: [`
    .demo-banner {
      display: flex;
      flex-wrap: wrap;
      gap: 0.35rem 0.85rem;
      align-items: baseline;
      justify-content: center;
      padding: 0.55rem 0.9rem;
      background: #1f1a12;
      color: #f3e6c8;
      font-size: 0.82rem;
      line-height: 1.35;
      border-bottom: 1px solid rgba(201, 162, 39, 0.45);
      text-align: center;
    }
    .demo-banner strong {
      color: #e2c36a;
      font-weight: 700;
      letter-spacing: 0.02em;
    }
  `]
})
export class DemoBannerComponent {
  readonly ativo = !!environment.demoMode;
  readonly credenciais = DEMO_CREDENCIAIS;
}
