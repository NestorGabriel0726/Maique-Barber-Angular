import { AfterViewInit, Directive, ElementRef, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

/** Native dialog keeps focus inside and restores it to the opener when closed. */
@Directive({ selector: 'dialog[mbModal]', standalone: true })
export class ModalDirective implements AfterViewInit {
  private readonly platform = inject(PLATFORM_ID);
  private readonly dialog = inject(ElementRef<HTMLDialogElement>).nativeElement;

  ngAfterViewInit() {
    if (isPlatformBrowser(this.platform) && !this.dialog.open) this.dialog.showModal();
  }
}
