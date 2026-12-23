import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { MatchesService } from '../../services/matches.service';
import { errorText } from '../../services/errors';
import type { Match, Team } from '../../models/api.models';
@Component({imports:[RouterLink, DatePipe], template:`
<section class="page-shell">
  <div class="page-heading"><div><p class="eyebrow">MATCH CENTRE</p><h1>Cricket, ball by ball.</h1><p>Follow the match, predict the next over and join the conversation.</p></div><button class="button outline" (click)="load()">Refresh matches</button></div>
  @if (loading()) { <div class="panel state" role="status"><span class="spinner"></span> Loading matches…</div> }
  @else if (error()) { <div class="panel state" role="alert">{{error()}} <button class="button primary" (click)="load()">Retry</button></div> }
  @else if (!matches().length) { <div class="panel state">No matches are available.</div> }
  @else {
    <div class="match-grid">
      @for (m of matches(); track m.id) {
        <a class="panel match-tile" [routerLink]="['/matches',m.id]">
          <div class="row-between"><span class="status-pill" [class.is-live]="m.status==='Live'"><span class="dot"></span>{{m.status}}</span><span class="muted">{{m.oversPerInnings}} overs</span></div>
          <h2>{{m.name}}</h2>
          <div class="tile-teams">
            <div class="team-circle">{{team(m.teamAId)?.shortName || 'A'}}</div><div><b>{{team(m.teamAId)?.name || 'Team A'}}</b></div>
            <span class="muted">vs</span>
            <div class="team-circle away">{{team(m.teamBId)?.shortName || 'B'}}</div><div><b>{{team(m.teamBId)?.name || 'Team B'}}</b></div>
          </div>
          <div class="row-between tile-footer"><span>{{m.startTime | date:'MMM d, h:mm a'}}</span><strong>Open match →</strong></div>
        </a>
      }
    </div>
  }
</section>`})
export class MatchesPage implements OnInit {
  private api=inject(MatchesService); matches=signal<Match[]>([]); teams=signal<Team[]>([]); loading=signal(true); error=signal('');
  ngOnInit(){void this.load();}
  team(id:number){return this.teams().find(t=>t.id===id);}
  async load(){this.loading.set(true);this.error.set('');try{
    const [matches,teams]=await Promise.all([this.api.list(),this.api.teams()]);
    this.matches.set(matches);this.teams.set(teams);
  }catch(e){this.error.set(errorText(e,'Unable to load matches.'));}finally{this.loading.set(false);}}
}
