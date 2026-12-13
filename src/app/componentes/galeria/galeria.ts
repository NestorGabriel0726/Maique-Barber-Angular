import { isPlatformBrowser } from '@angular/common';
import { Component, PLATFORM_ID, inject } from '@angular/core';

@Component({
  selector: 'app-galeria',
  standalone: true,
  imports: [],
  templateUrl: './galeria.html',
  styleUrl: './galeria.css',
})
export class Galeria {
  readonly animarGaleria = isPlatformBrowser(inject(PLATFORM_ID)) &&
    typeof matchMedia === 'function' && !matchMedia('(prefers-reduced-motion: reduce)').matches;
}
