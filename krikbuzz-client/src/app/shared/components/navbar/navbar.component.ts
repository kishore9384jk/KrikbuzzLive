import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [RouterLink],
  template: `
    <nav class="navbar navbar-expand-lg kb-navbar sticky-top">
      <div class="container">
        <a class="navbar-brand kb-brand" routerLink="/">
          <span class="kb-ball"></span> Krikbuzz <span class="kb-live">LIVE</span>
        </a>
        <button class="navbar-toggler border-0" type="button" data-bs-toggle="collapse"
                data-bs-target="#kbNav" aria-controls="kbNav" aria-expanded="false" aria-label="Toggle navigation">
          <span class="navbar-toggler-icon"></span>
        </button>
        <div class="collapse navbar-collapse" id="kbNav">
          <ul class="navbar-nav ms-auto">
            <li class="nav-item"><a class="nav-link active" routerLink="/">Home</a></li>
          </ul>

<div class="d-flex align-items-center gap-3">
  <a routerLink="/login" class="btn btn-outline-light">
    Login
  </a>

  <a routerLink="/signup" class="btn btn-danger">
    Sign Up
  </a>
</div>

        </div>
      </div>
    </nav>
  `
})
export class NavbarComponent {}
