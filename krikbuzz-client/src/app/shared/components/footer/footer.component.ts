import { Component } from '@angular/core';

@Component({
  selector: 'app-footer',
  standalone: true,
  template: `
    <footer class="kb-footer py-4 mt-auto">
      <div class="container d-flex flex-column flex-md-row justify-content-between align-items-center gap-2">
        <span class="fw-semibold">Krikbuzz <span class="kb-live">LIVE</span></span>
        <small class="text-secondary">&copy; {{ year }} Krikbuzz Live. Phase 1 – Project Foundation.</small>
      </div>
    </footer>
  `
})
export class FooterComponent {
  readonly year = new Date().getFullYear();
}
