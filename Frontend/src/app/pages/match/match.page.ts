import { Component, OnInit, OnDestroy, inject, signal, computed, effect, untracked } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { Subscription } from 'rxjs';
import { MatchesService } from '../../services/matches.service';
import { AuthService } from '../../services/auth.service';
import { LiveService } from '../../services/live.service';
import { ChatService } from '../../services/chat.service';
import { errorText } from '../../services/errors';
import type { Ball, Bucket, LeaderboardEntry, Match, Team } from '../../models/api.models';
import { blankInnings, nextPrediction, ballLabel, overs, runRate } from '../../models/score.models';

type Tab = 'commentary' | 'scorecard' | 'chat' | 'ask';
@Component({
  imports:[RouterLink, FormsModule, DatePipe],
  providers:[LiveService, ChatService],
  templateUrl:'./match.page.html'
})
export class MatchPage implements OnInit, OnDestroy {
  private api=inject(MatchesService); private route=inject(ActivatedRoute);
  auth=inject(AuthService); live=inject(LiveService); chat=inject(ChatService);
  match=signal<Match|null>(null); teams=signal<Team[]>([]); loading=signal(true); error=signal('');
  tab=signal<Tab>('commentary'); readonly tabs:{id:Tab;label:string}[]=[{id:'commentary',label:'Commentary'},{id:'scorecard',label:'Scorecard'},{id:'chat',label:'Fan chat'},{id:'ask',label:'Ask the match'}];
  readonly score=this.live.state;
  readonly current=computed(()=>this.score().innings[this.score().current]??blankInnings(this.score().current));
  readonly previous=computed(()=>this.score().current%2===0?this.score().innings[this.score().current-1]:undefined);
  readonly battingTeam=computed(()=>this.teamFor(this.current().number));
  readonly bowlingTeam=computed(()=>this.teamFor(this.current().number+1));
  readonly currentPair=computed(()=>Object.values(this.score().innings).filter(i=>i.number>=(this.score().current%2===0?this.score().current-1:this.score().current)).sort((a,b)=>b.number-a.number));
  readonly target=computed(()=>this.previous() ? this.previous()!.runs+1 : null);
  readonly predictionTarget=computed(()=>this.match() && this.match()!.status !== 'Completed' ? nextPrediction(this.score(),this.match()!.oversPerInnings,this.match()!.id==='demo'):null);
  readonly connected=computed(()=>this.live.connection()==='online');
  readonly connectionLabel=computed(()=>({loading:'Loading history',connecting:'Connecting',online:'Connected',reconnecting:'Reconnecting',offline:'Offline'}[this.live.connection()]));
  readonly buckets:Bucket[]=['0-5','6-10','11+'];
  selection=signal<{key:string;bucket:Bucket}|null>(null); predictions=signal<Record<string,Bucket>>({}); predictionBusy=signal(false); predictionError=signal(''); predictionSuccess=signal('');
  leaderboard=signal<LeaderboardEntry[]>([]); leaderLoading=signal(true); leaderError=signal('');
  message=''; chatBusy=signal(false); chatError=signal('');
  question=''; askBusy=signal(false); askError=signal(''); answer=signal<{question:string;answer:string}|null>(null);
  readonly suggestions=['Who is the top scorer?','What is the run rate?','Who has the most wickets?'];
  private sub?:Subscription; private poll?:ReturnType<typeof setInterval>; private epoch=0; private leaderboardPending=false;
  readonly overs=overs; readonly runRate=runRate; readonly ballLabel=ballLabel; readonly objectValues=Object.values;
  constructor(){
    effect(()=>{const id=this.match()?.id; const user=this.auth.user(); untracked(()=>{if(id&&user)void this.chat.connect(id);else this.chat.stop();});});
  }
  ngOnInit(){this.sub=this.route.paramMap.subscribe(p=>void this.load(p.get('id')??'demo'));}
  ngOnDestroy(){this.epoch++;this.sub?.unsubscribe();clearInterval(this.poll);this.live.stop();this.chat.stop();}
  async load(id:string){
    const epoch=++this.epoch; clearInterval(this.poll);this.live.stop();this.chat.stop();this.match.set(null);this.loading.set(true);this.error.set('');
    this.leaderboard.set([]);this.leaderLoading.set(true);this.leaderError.set('');this.leaderboardPending=false;this.selection.set(null);this.predictions.set({});this.predictionError.set('');this.predictionSuccess.set('');this.predictionBusy.set(false);this.answer.set(null);this.askError.set('');this.askBusy.set(false);this.chatError.set('');this.chatBusy.set(false);this.question='';this.message='';this.tab.set('commentary');
    try{
      const [board,teams]=await Promise.all([this.api.scoreboard(id),this.api.teams()]);
      if(epoch!==this.epoch)return;
      this.teams.set(teams);this.match.set(board.match);this.loading.set(false);
      void this.live.start(board.match);
      void this.refreshLeaderboard();
      this.poll=setInterval(()=>void this.refreshLeaderboard(),2500);
    }catch(e){if(epoch===this.epoch){this.error.set(errorText(e,'Could not load this match.'));this.loading.set(false);}}
  }
  retry(){void this.load(this.route.snapshot.paramMap.get('id')??'demo');}
  teamFor(innings:number){const m=this.match();return this.teams().find(t=>t.id===(innings%2===1?m?.teamAId:m?.teamBId));}
  playerName(id:number){return this.teams().flatMap(t=>t.players).find(p=>p.id===id)?.name??'Player '+id;}
  latest(){return this.score().recent[0];}
  ballClass(b:Ball){return b.wicket?'wicket':b.runs===6?'six':b.runs===4?'four':b.extras?'extra':'normal';}
  predictionKey(){const target=this.predictionTarget();return target?target.innings+':'+target.over:'';}
  choose(bucket:Bucket){this.selection.set({key:this.predictionKey(),bucket});this.predictionError.set('');}
  selected(){const sel=this.selection();return sel?.key===this.predictionKey()?sel.bucket:null;}
  async predict(){
    const target=this.predictionTarget(), bucket=this.selected(), id=this.match()?.id, key=this.predictionKey(), epoch=this.epoch;
    if(!target||!bucket||!id||this.predictionBusy()||this.auth.user()?.role!=='Fan'||!this.connected())return;
    this.predictionBusy.set(true);this.predictionError.set('');this.predictionSuccess.set('');
    try{const r=await this.api.predict(id,target.innings,target.over,bucket);if(epoch!==this.epoch)return;this.predictions.update(p=>({...p,[key]:r.bucket}));this.predictionSuccess.set('Prediction locked: innings '+r.innings+', over '+r.over+' · '+r.bucket+' runs.');void this.refreshLeaderboard();}
    catch(e){if(epoch===this.epoch)this.predictionError.set(errorText(e,'Prediction failed.'));}
    finally{if(epoch===this.epoch)this.predictionBusy.set(false);}
  }
  async refreshLeaderboard(){
    const id=this.match()?.id,epoch=this.epoch;if(!id||this.leaderboardPending)return;this.leaderboardPending=true;
    try{const rows=await this.api.leaderboard(id);if(epoch===this.epoch){this.leaderboard.set(rows);this.leaderError.set('');}}
    catch(e){if(epoch===this.epoch)this.leaderError.set(errorText(e,'Leaderboard unavailable.'));}
    finally{if(epoch===this.epoch){this.leaderLoading.set(false);this.leaderboardPending=false;}}
  }
  async sendChat(){
    const id=this.match()?.id,text=this.message.trim(),epoch=this.epoch;
    if(!id||!text||text.length>300||this.chatBusy()||!this.auth.user())return;
    this.chatBusy.set(true);this.chatError.set('');
    try{const msg=await this.api.chat(id,text);if(epoch===this.epoch){this.chat.add(msg);if(this.message.trim()===text)this.message='';}}
    catch(e){if(epoch===this.epoch)this.chatError.set(errorText(e,'Could not send your message.'));}
    finally{if(epoch===this.epoch)this.chatBusy.set(false);}
  }
  async ask(prompt?:string){
    const id=this.match()?.id,q=(prompt??this.question).trim(),epoch=this.epoch;
    if(!id||q.length<3||q.length>300||this.askBusy())return;
    this.askBusy.set(true);this.askError.set('');this.question=q;this.answer.set(null);
    try{const r=await this.api.ask(id,q);if(epoch===this.epoch)this.answer.set({question:q,answer:r.answer});}
    catch(e){if(epoch===this.epoch)this.askError.set(errorText(e,'Could not answer this question.'));}
    finally{if(epoch===this.epoch)this.askBusy.set(false);}
  }
  trackLeader(i:number,row:LeaderboardEntry){return i+':'+row.name;}
}
