import { Component, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { errorText } from '../../services/errors';
@Component({imports:[FormsModule, RouterLink], template:`
<section class="auth-layout">
  <div class="auth-art"><div class="brand-mark large"><span></span><i></i></div><p class="eyebrow">KRIKBUZZ LIVE</p><h1>Every ball.<br>Every fan.</h1><p>Make your predictions, climb the live leaderboard, and watch the match together.</p><div class="auth-pitch"></div></div>
  <div class="panel auth-card">
    <p class="eyebrow">YOUR MATCH DAY</p>
    <h1>{{signup() ? 'Create your account' : 'Welcome back'}}</h1>
    <p class="muted">{{signup() ? 'Join as a fan and get in the game.' : 'Sign in to make predictions and chat.'}}</p>
    <form (ngSubmit)="submit()" #form="ngForm">
      @if(signup()) { <label for="name">Name</label><input id="name" name="name" [(ngModel)]="name" autocomplete="name" required minlength="2" maxlength="80" placeholder="Your name"> }
      <label for="email">Email address</label><input id="email" name="email" type="email" [(ngModel)]="email" autocomplete="email" required email maxlength="254" placeholder="you@example.com">
      <label for="password">Password</label><input id="password" name="password" [type]="showPassword()?'text':'password'" [(ngModel)]="password" [autocomplete]="signup()?'new-password':'current-password'" required maxlength="128" [minlength]="signup()?10:1" aria-describedby="password-help" placeholder="Enter password">
      <div class="row-between small"><span id="password-help" class="muted">{{signup()?'10+ characters, upper and lower case, number and symbol.':''}}</span><button type="button" class="text-button" (click)="showPassword.update(v=>!v)">{{showPassword()?'Hide':'Show'}}</button></div>
      @if(error()){<div class="alert error" role="alert">{{error()}}</div>}
      <button class="button primary wide" type="submit" [disabled]="form.invalid || busy()">{{busy()?'Please wait…':signup()?'Create account':'Sign in'}}</button>
    </form>
    <p class="auth-switch">{{signup()?'Already a fan?':'New here?'}} <a [routerLink]="signup()?'/login':'/signup'" [queryParams]="{returnUrl: returnUrl}">{{signup()?'Sign in':'Create an account'}}</a></p>
    <a routerLink="/matches/demo" class="text-button">Continue watching as a guest →</a>
  </div>
</section>`})
export class AuthPage {
  private route=inject(ActivatedRoute); private router=inject(Router); private auth=inject(AuthService);
  signup=signal(this.route.snapshot.routeConfig?.path==='signup'); name=''; email=''; password=''; busy=signal(false); error=signal(''); showPassword=signal(false);
  returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '';
  async submit(){
    if(this.busy())return;
    this.error.set('');this.busy.set(true);
    try{
      if(this.signup()){
        if(!/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\p{L}\p{N}]).{10,128}$/u.test(this.password)){this.error.set('Use 10–128 characters with upper case, lower case, number and symbol.');return;}
        await this.auth.signup(this.email.trim(), this.password, this.name.trim());
      } else await this.auth.login(this.email.trim(), this.password);
      const dest = /^\/(matches(?:\/[^/?#]+)?|admin)$/.test(this.returnUrl) ? this.returnUrl : this.auth.user()?.role==='Admin'?'/admin':'/matches/demo';
      await this.router.navigateByUrl(dest);
    }catch(e){this.error.set(errorText(e,'Sign-in failed. Check your details and try again.'));}finally{this.busy.set(false);}
  }
}
