import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { PreferencesService } from './services/preferences.service';
import { AuthService } from './services/auth.service';
@Component({
  selector:'app-root', imports:[RouterOutlet, RouterLink, RouterLinkActive],
  template: `
  <a href="#main-content" class="skip-link">Skip to main content</a>
  <header class="site-header">
    <div class="header-inner">
      <a class="brand" routerLink="/matches/demo" aria-label="Krikbuzz Live home">
        <span class="brand-mark" aria-hidden="true"><span></span><i></i></span><span>krikbuzz<span class="brand-accent">.</span><small>LIVE</small></span>
      </a>
      <nav aria-label="Main navigation">
        <a routerLink="/matches" routerLinkActive="active" [routerLinkActiveOptions]="{exact:true}">Matches</a>
        <a routerLink="/matches/demo" routerLinkActive="active">Live centre</a>
        @if(auth.user()?.role === 'Admin'){ <a routerLink="/admin" routerLinkActive="active">Admin</a> }
      </nav>
      <div class="account">
        @if(prefs.canInstall()){<button class="button ghost compact install-button" (click)="prefs.install()">Install app</button>}
        <button class="theme-button" [attr.aria-label]="prefs.theme()==='dark'?'Switch to light mode':'Switch to dark mode'" (click)="prefs.toggle()">{{prefs.theme()==='dark'?'☀':'☾'}}</button>
        @if(auth.user(); as user){
          <span class="avatar" aria-hidden="true">{{user.name.slice(0,1).toUpperCase()}}</span>
          <span class="account-name">{{user.name}}<small>{{user.role}}</small></span>
          <button class="button ghost compact" (click)="logout()">Sign out</button>
        } @else {
          <a routerLink="/login" class="button outline compact">Sign in</a>
          <a routerLink="/signup" class="button primary compact signup-link">Join free</a>
        }
      </div>
    </div>
  </header>
  <main id="main-content" tabindex="-1"><router-outlet /></main>
  <footer class="site-footer"><span>Krikbuzz Live</span>@if(prefs.canInstall()){<button class="button outline compact footer-install" (click)="prefs.install()">Install app</button>}<span>Simulated cricket</span></footer>
  `
})
export class AppComponent {
  auth = inject(AuthService);
  prefs = inject(PreferencesService);
  private router = inject(Router);
  async logout() { await this.auth.logout(); if (this.router.url.startsWith('/admin')) await this.router.navigate(['/matches/demo']); }
}
