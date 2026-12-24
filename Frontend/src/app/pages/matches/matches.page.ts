import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatchesService } from '../../services/matches.service';
import { OfflineService } from '../../services/offline.service';
import { errorText } from '../../services/errors';
import type { Match, Team } from '../../models/api.models';
@Component({imports:[RouterLink,DatePipe,FormsModule],template:`
<section class="page-shell fixtures-shell">
  <div class="fixtures-banner"><div><span class="status-pill is-live"><span class="dot"></span> Always-live demo</span><h1>Cricket, together.</h1><p>Follow every delivery, call the next over and join the fans.</p><a class="button primary" routerLink="/matches/demo">Watch live match →</a></div><div class="stadium-graphic" aria-hidden="true"><span></span><i></i></div></div>
  <div class="page-heading"><div><h1>Matches</h1><p>Find live games, upcoming fixtures and completed results.</p></div><button class="button outline" (click)="load()">↻ Refresh</button></div>
  <div class="fixture-toolbar"><div class="feed-filters" aria-label="Match status">@for(f of filters;track f){<button [class.active]="filter()===f" [attr.aria-pressed]="filter()===f" (click)="filter.set(f)">{{f}} <span>{{count(f)}}</span></button>}</div><input aria-label="Search matches" placeholder="Search fixtures…" [ngModel]="search()" (ngModelChange)="search.set($event)"></div>
  @if (loading()) { <div class="panel state" role="status"><span class="spinner"></span> Loading matches…</div> }
  @else {
    @if(error()){<div class="alert warning" role="alert">{{error()}} <button class="text-button" (click)="load()">Retry</button></div>}
    @if(!filtered().length){<div class="panel state">No matching fixtures.</div>}
    <div class="match-grid">
      @for (m of filtered(); track m.id) {
        <a class="panel match-tile" [routerLink]="['/matches',m.id]">
          <div class="row-between"><span class="status-pill" [class.is-live]="m.status==='Live'"><span class="dot"></span>{{m.status}}</span><span class="muted small">{{m.oversPerInnings}} overs</span></div>
          <h2>{{m.name}}</h2>
          <div class="tile-teams"><div class="team-circle">{{team(m.teamAId)?.shortName || 'A'}}</div><div><b>{{team(m.teamAId)?.name || 'Team A'}}</b></div><span class="muted">vs</span><div class="team-circle away">{{team(m.teamBId)?.shortName || 'B'}}</div><div><b>{{team(m.teamBId)?.name || 'Team B'}}</b></div></div>
          <div class="row-between tile-footer"><span>{{m.startTime | date:'MMM d, h:mm a'}}</span><strong>Open match →</strong></div>
        </a>
      }
    </div>
  }
</section>`})
export class MatchesPage implements OnInit {
  private api=inject(MatchesService);private cache=inject(OfflineService);
  matches=signal<Match[]>([]); teams=signal<Team[]>([]); loading=signal(true); error=signal('');filter=signal('All');search=signal('');
  filters=['All','Live','Scheduled','Completed'];
  filtered=computed(()=>this.matches().filter(m=>(this.filter()==='All'||m.status===this.filter())&&m.name.toLowerCase().includes(this.search().trim().toLowerCase())));
  count(status:string){return this.matches().filter(m=>status==='All'||m.status===status).length;}
  ngOnInit(){void this.load();}
  team(id:number){return this.teams().find(t=>t.id===id);}
  async load(){this.loading.set(true);this.error.set('');try{
    const [matches,teams]=await Promise.all([this.api.list(),this.api.teams()]);this.matches.set(matches);this.teams.set(teams);
  }catch(e){const cached=this.cache.list();if(cached.length){this.matches.set(cached.map(c=>c.match));this.teams.set(cached.flatMap(c=>c.teams));this.error.set('Offline · showing previously viewed matches.');}else this.error.set(errorText(e,'Unable to load matches.'));}finally{this.loading.set(false);}}
}
