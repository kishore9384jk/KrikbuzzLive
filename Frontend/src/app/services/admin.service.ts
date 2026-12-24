import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { AdminOverview,AiStatus,CreateTeam,CreateMatch,UpdateMatch,Match,Team,BallInput,Ball,Role } from '../models/api.models';
@Injectable({providedIn:'root'})
export class AdminService {
  private http=inject(HttpClient);
  private path(id:string){return '/api/matches/'+encodeURIComponent(id);}
  overview(){return firstValueFrom(this.http.get<AdminOverview>('/api/admin/overview'));}
  aiStatus(){return firstValueFrom(this.http.get<AiStatus>('/api/admin/ai-status'));}
  createTeam(dto:CreateTeam){return firstValueFrom(this.http.post<Team>('/api/teams',dto));}
  createMatch(dto:CreateMatch){return firstValueFrom(this.http.post<Match>('/api/matches',dto));}
  updateMatch(id:string,dto:UpdateMatch){return firstValueFrom(this.http.put<Match>(this.path(id),dto));}
  control(id:string,action:'start'|'pause'|'resume'){return firstValueFrom(this.http.post<Match>(this.path(id)+'/control',{action}));}
  ball(id:string,dto:BallInput){return firstValueFrom(this.http.post<Ball>(this.path(id)+'/balls',dto));}
  changeRole(id:string,role:Role){return firstValueFrom(this.http.post('/api/admin/users/'+encodeURIComponent(id)+'/role',{role}));}
}
