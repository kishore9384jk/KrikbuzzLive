import { Component, inject, signal, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatchesService } from '../../services/matches.service';
import { AuthService } from '../../services/auth.service';
import { errorText } from '../../services/errors';
import type { Match } from '../../models/api.models';
@Component({imports:[FormsModule, RouterLink],template:`
<section class="page-shell narrow"><div class="page-heading"><div><p class="eyebrow">ADMIN ONLY</p><h1>Match simulator</h1><p>Record additional deliveries using the protected simulation endpoint.</p></div></div>
  <div class="panel form-panel"><h2>Generate deliveries</h2>
    @if(error()){<div role="alert" class="alert error">{{error()}}</div>}
    @if(result()){<div role="status" class="alert success">{{result()}}</div>}
    @if(loading()){<p role="status">Loading matches…</p>} @else {
      <form (ngSubmit)="submit()" #form="ngForm">
        <label for="match-id">Match</label><select id="match-id" name="match" [(ngModel)]="selected" required>@for(m of matches();track m.id){<option [value]="m.id">{{m.name}}</option>}</select>
        <label for="count">Number of deliveries (1–30)</label><input type="number" id="count" name="count" [(ngModel)]="count" min="1" max="30" required step="1">
        <button class="button primary wide" [disabled]="form.invalid||busy()||auth.user()?.role!=='Admin'">{{busy()?'Simulating…':'Simulate deliveries'}}</button>
      </form>
      <a [routerLink]="['/matches',selected]" class="text-button">View live match →</a>
    }
  </div>
  <p class="muted small">The backend owns ordering, scoring and role checks. The demo simulator runs independently of this control.</p>
</section>`})
export class AdminPage implements OnInit {
  api=inject(MatchesService);auth=inject(AuthService);matches=signal<Match[]>([]);loading=signal(true);busy=signal(false);error=signal('');result=signal('');selected='demo';count=1;
  async ngOnInit(){try{this.matches.set(await this.api.list());if(!this.matches().some(m=>m.id==='demo'))this.selected=this.matches()[0]?.id??'';}catch(e){this.error.set(errorText(e));}finally{this.loading.set(false);}}
  async submit(){if(this.busy()||!Number.isInteger(this.count)||this.count<1||this.count>30)return;this.busy.set(true);this.error.set('');this.result.set('');try{const r=await this.api.simulate(this.selected,this.count);this.result.set(r.balls.length+' deliveries recorded.');}catch(e){this.error.set(errorText(e));}finally{this.busy.set(false);}}
}
