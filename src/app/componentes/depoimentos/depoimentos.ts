import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

interface Depoimento {
  nome: string;
  texto: string;
}

@Component({
  selector: 'app-depoimentos',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './depoimentos.html',
  styleUrl: './depoimentos.css'
})
export class Depoimentos {
  
  depoimentos: Depoimento[] = [
    {
      nome: 'Lucas Silva',
      texto: 'Melhor corte que já fiz na vida! O atendimento do início ao fim é impecável. A cerveja gelada e a conversa de alto nível fazem a diferença.'
    },
    {
      nome: 'Bruno Souza',
      texto: 'O ambiente é sensacional. O cuidado com a higiene e a precisão da navalha na barba me tornaram cliente fiel. Recomendo muito o trabalho do Maique!'
    },
    {
      nome: 'Rafael Oliveira',
      texto: 'Espaço extremamente premium. Mais que um simples corte de cabelo, é uma experiência de relaxamento excelente. Profissionais extremamente atenciosos.'
    },
    {
      nome: 'Mateus Santos',
      texto: 'Minha barba nunca ficou tão bem alinhada. O design feito com toalha quente é outro nível de conforto. Vale cada centavo.'
    }
  ];

  slideAtivo = 0;
  private inicioGesto?: { id: number; x: number; y: number };

  iniciarGesto(evento: PointerEvent) {
    if (evento.pointerType !== 'touch' && evento.pointerType !== 'pen') return;
    this.inicioGesto = { id: evento.pointerId, x: evento.clientX, y: evento.clientY };
  }

  finalizarGesto(evento: PointerEvent) {
    const inicio = this.inicioGesto;
    this.inicioGesto = undefined;
    if (!inicio || evento.pointerId !== inicio.id) return;
    const dx = evento.clientX - inicio.x;
    const dy = evento.clientY - inicio.y;
    if (Math.abs(dx) < 40 || Math.abs(dx) <= Math.abs(dy) * 1.25) return;
    if (dx < 0) this.cliqueProximo();
    else this.cliqueAnterior();
  }

  cancelarGesto() { this.inicioGesto = undefined; }


  cliqueProximo() {
    this.slideAtivo = (this.slideAtivo + 1) % this.depoimentos.length;
  }

  cliqueAnterior() {
    this.slideAtivo = (this.slideAtivo - 1 + this.depoimentos.length) % this.depoimentos.length;
  }

  irParaSlide(index: number) {
    this.slideAtivo = index;
  }
}
