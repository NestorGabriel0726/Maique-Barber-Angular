import { afterNextRender, ApplicationRef, Component, DestroyRef, ElementRef, inject } from '@angular/core';

type Moments = {
  mount(element: HTMLElement): Promise<unknown>;
  unmountAll(root: HTMLElement): void;
};

@Component({
  selector: 'app-sobre',
  standalone: true,
  templateUrl: './sobre.html',
  styleUrl: './sobre.css',
})
export class Sobre {
  constructor() {
    const host = inject(ElementRef).nativeElement as HTMLElement;
    const app = inject(ApplicationRef);
    const destroy = inject(DestroyRef);
    let kit: Moments | undefined;
    destroy.onDestroy(() => kit?.unmountAll(host));

    afterNextRender(() => {
      // O módulo altera os nós de texto; aguarde o Angular terminar a hidratação.
      void app.whenStable().then(async () => {
        const element = host.querySelector<HTMLElement>('[data-moment]');
        if (!element || destroy.destroyed) return;
        const source = new URL('assets/moments/moments.js', document.baseURI).href;
        kit = await import(/* @vite-ignore */ source) as Moments;
        if (destroy.destroyed) return;
        await kit.mount(element);
        if (destroy.destroyed) kit.unmountAll(host);
      }).catch(() => { /* Sem animação, o texto permanece legível. */ });
    });
  }
}
