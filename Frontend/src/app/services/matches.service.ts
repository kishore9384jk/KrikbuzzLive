import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { Ball, BallsResponse, Bucket, ChatMessage, LeaderboardEntry, Match, Prediction, Scoreboard, Team } from '../models/api.models';
@Injectable({ providedIn: 'root' })
export class MatchesService {
  private http = inject(HttpClient);
  private path(id: string) { return '/api/matches/' + encodeURIComponent(id); }
  health() { return firstValueFrom(this.http.get<{status:string}>('/api/health')); }
  list() { return firstValueFrom(this.http.get<Match[]>('/api/matches')); }
  scoreboard(id: string) { return firstValueFrom(this.http.get<Scoreboard>(this.path(id))); }
  teams() { return firstValueFrom(this.http.get<Team[]>('/api/teams')); }
  balls(id: string, since: number) { return firstValueFrom(this.http.get<BallsResponse>(this.path(id) + '/balls', {params:{since}})).then(r => r.balls); }
  predict(id: string, innings: number, over: number, bucket: Bucket) { return firstValueFrom(this.http.post<Prediction>(this.path(id) + '/predictions', {innings,over,bucket})); }
  leaderboard(id: string) { return firstValueFrom(this.http.get<LeaderboardEntry[]>(this.path(id) + '/leaderboard')); }
  chat(id: string, text: string) { return firstValueFrom(this.http.post<ChatMessage>(this.path(id) + '/chat', {text})); }
  ask(id: string, question: string) { return firstValueFrom(this.http.post<{answer:string}>(this.path(id) + '/ask', {question})); }
  simulate(id: string, count: number) { return firstValueFrom(this.http.post<BallsResponse>(this.path(id) + '/simulate', {count})); }
}
