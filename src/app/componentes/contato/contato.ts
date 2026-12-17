import { afterNextRender, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DIAS_DA_SEMANA, DiaExpediente, HorariosService } from '../../core/horarios.service';

@Component({
  selector: 'app-contato',
  standalone: true,
  templateUrl: './contato.html',
  styleUrl: './contato.css',
})
export class Contato {
  private readonly horarios = inject(HorariosService);
  private readonly destroyRef = inject(DestroyRef);
  readonly expediente = signal<string[] | null>(null);
  readonly falhou = signal(false);

  constructor() {
    afterNextRender(() => {
      this.horarios.expedientePublico().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: dias => this.expediente.set(this.agrupar(dias)),
        error: () => this.falhou.set(true),
      });
    });
  }

  private agrupar(dias: DiaExpediente[]) {
    const grupos: { inicio: number; fim: number; horas: string }[] = [];
    // Na página, a semana começa na segunda.
    for (const dia of [...dias].sort((a, b) => (a.diaSemana || 7) - (b.diaSemana || 7))) {
      if (!dia.periodos.length) continue;
      const indice = dia.diaSemana || 7;
      const horas = dia.periodos.map(p => `${p.inicio} às ${p.fim}`).join(' e ');
      const anterior = grupos.at(-1);
      if (anterior && anterior.fim === indice - 1 && anterior.horas === horas) anterior.fim = indice;
      else grupos.push({ inicio: indice, fim: indice, horas });
    }

    return grupos.map(({ inicio, fim, horas }) =>
      `${DIAS_DA_SEMANA[inicio % 7]}${inicio === fim ? '' : ' a ' + DIAS_DA_SEMANA[fim % 7].toLowerCase()}: ${horas}`);
  }
}
