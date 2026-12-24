import { Component, OnInit, OnDestroy, inject, signal, computed, effect, untracked } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { Subscription } from 'rxjs';
import { MatchesService } from '../../services/matches.service';
import { AuthService } from '../../services/auth.service';
import { LiveService } from '../../services/live.service';
import { OfflineService } from '../../services/offline.service';
import { PushService } from '../../services/push.service';
import { ChatService } from '../../services/chat.service';
import { errorText } from '../../services/errors';
import type { Ball, Bucket, LeaderboardEntry, Match, Team, InningsSummary, PushSubscriptionDto } from '../../models/api.models';
import { blankInnings, nextPrediction, ballLabel, overs, runRate } from '../../models/score.models';

type Tab = 'commentary' | 'scorecard' | 'chat' | 'ask' | 'summary';
type Recognition = {lang:string;interimResults:boolean;onresult:((e:{results:ArrayLike<ArrayLike<{transcript:string}>>})=>void)|null;onerror:((e:{error:string})=>void)|null;onend:(()=>void)|null;start:()=>void;abort:()=>void};
type RecognitionCtor = new()=>Recognition;
@Component({
  imports:[RouterLink, FormsModule, DatePipe],
  providers:[LiveService, ChatService],
  templateUrl:'./match.page.html'
})
export class MatchPage implements OnInit, OnDestroy {
  private api=inject(MatchesService); private route=inject(ActivatedRoute);
  private offline=inject(OfflineService);private push=inject(PushService);
  auth=inject(AuthService); live=inject(LiveService); chat=inject(ChatService);
  match=signal<Match|null>(null); teams=signal<Team[]>([]); loading=signal(true); error=signal('');
  tab=signal<Tab>('commentary'); readonly tabs:{id:Tab;label:string}[]=[{id:'commentary',label:'Commentary'},{id:'scorecard',label:'Scorecard'},{id:'chat',label:'Fan chat'},{id:'ask',label:'Ask the match'},{id:'summary',label:'Highlights'}];
  readonly score=this.live.state;
  savedAt=signal('');ready=signal(false);
  readonly progress=computed(()=>Math.min(100,100*this.current().legal/((this.match()?.oversPerInnings??20)*6)));
  highlights=signal<InningsSummary|null>(null);summaryBusy=signal(false);summaryError=signal('');summaryInnings=signal(0);
  readonly finishedInnings=computed(()=>{const s=this.score();return s.completed?s.current:s.current-1;});
  notifyBusy=signal(false);notifyError=signal('');notifyInfo=signal('');subscriptions=signal<PushSubscriptionDto[]>([]);
  readonly matchSubscriptions=computed(()=>this.subscriptions().filter(s=>s.matchId===this.match()?.id));
  private recognition?:Recognition;listening=signal(false);
  private speechCtor=()=>{const w=window as unknown as {SpeechRecognition?:RecognitionCtor;webkitSpeechRecognition?:RecognitionCtor};return w.SpeechRecognition??w.webkitSpeechRecognition;};
  readonly voiceSupported=!!this.speechCtor();
  feedFilter=signal<'all'|'big'>('all');
  readonly visibleFeed=computed(()=>this.score().recent.filter(b=>this.feedFilter()==='all'||b.wicket||b.runs>=4).slice(0,70));

  readonly current=computed(()=>this.score().innings[this.score().current]??blankInnings(this.score().current));
  readonly previous=computed(()=>this.score().current%2===0?this.score().innings[this.score().current-1]:undefined);
  readonly battingTeam=computed(()=>this.teamFor(this.current().number));
  readonly bowlingTeam=computed(()=>this.teamFor(this.current().number+1));
  readonly currentPair=computed(()=>Object.values(this.score().innings).filter(i=>i.number>=(this.score().current%2===0?this.score().current-1:this.score().current)).sort((a,b)=>b.number-a.number));
  readonly target=computed(()=>this.previous() ? this.previous()!.runs+1 : null);
  readonly predictionTarget=computed(()=>this.match() && this.match()!.status !== 'Completed' ? nextPrediction(this.score(),this.match()!.oversPerInnings,this.match()!.id==='demo'):null);
  readonly connected=computed(()=>this.ready()&&this.live.connection()==='online');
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
    effect(()=>{const id=this.match()?.id; const user=this.auth.user(); untracked(()=>{this.subscriptions.set([]);this.predictions.set({});this.notifyInfo.set('');this.notifyError.set('');if(id&&user){void this.chat.connect(id);void this.loadSubscriptions();}else this.chat.stop();});});
    effect(()=>{const m=this.match(),s=this.score(),teams=this.teams(),ready=this.ready(),connection=this.live.connection();if(m&&ready&&connection==='online'){const savedAt=new Date().toISOString();untracked(()=>{this.savedAt.set(savedAt);this.offline.save({match:{...m,currentInnings:s.current,status:s.completed?'Completed':s.seq?'Live':m.status},teams,state:s,savedAt});});}});

  }
  ngOnInit(){this.sub=this.route.paramMap.subscribe(p=>void this.load(p.get('id')??'demo'));}
  ngOnDestroy(){this.epoch++;this.recognition?.abort();this.sub?.unsubscribe();clearInterval(this.poll);this.live.stop();this.chat.stop();}
  async load(id:string){
    const epoch=++this.epoch; clearInterval(this.poll);this.live.stop();this.chat.stop();this.recognition?.abort();this.ready.set(false);this.match.set(null);this.highlights.set(null);this.summaryError.set('');this.summaryBusy.set(false);this.savedAt.set('');this.loading.set(true);this.error.set('');
    this.leaderboard.set([]);this.leaderLoading.set(true);this.leaderError.set('');this.leaderboardPending=false;this.notifyBusy.set(false);this.listening.set(false);this.selection.set(null);this.predictions.set({});this.predictionError.set('');this.predictionSuccess.set('');this.predictionBusy.set(false);this.answer.set(null);this.askError.set('');this.askBusy.set(false);this.chatError.set('');this.chatBusy.set(false);this.question='';this.message='';this.tab.set('commentary');
    const cached=this.offline.read(id);
    try{
      const [snapshot,teams]=await Promise.all([this.api.snapshot(id),this.api.teams()]);
      if(epoch!==this.epoch)return;
      this.teams.set(teams);this.match.set(snapshot.scoreboard.match);this.savedAt.set(snapshot.savedAt);
      const seed=cached&&cached.state.seq<=snapshot.lastSeq?cached.state:undefined;
      void this.live.start(snapshot.scoreboard.match,seed,snapshot);
      this.ready.set(true);this.loading.set(false);
      void this.refreshLeaderboard();
      this.poll=setInterval(()=>{if(navigator.onLine){void this.refreshLeaderboard();if(id!=='demo')void this.refreshMetadata();}},6000);
    }catch(e){if(epoch===this.epoch){
      if(cached){this.teams.set(cached.teams);this.match.set(cached.match);this.savedAt.set(cached.savedAt);void this.live.start(cached.match,cached.state);this.ready.set(true);this.live.notice.set('Showing saved scorecard until the server reconnects.');this.leaderLoading.set(false);this.poll=setInterval(()=>{if(navigator.onLine){void this.refreshLeaderboard();if(id!=='demo')void this.refreshMetadata();}},6000);}
      else this.error.set(errorText(e,'Could not load this match.'));
      this.loading.set(false);
    }}
  }
  private async refreshMetadata(){const id=this.match()?.id,epoch=this.epoch;if(!id)return;try{const b=await this.api.scoreboard(id);if(epoch===this.epoch)this.match.set(b.match);}catch{}}
  async loadSummary(innings=this.finishedInnings()){
    const id=this.match()?.id,epoch=this.epoch;if(!id||innings<1||this.summaryBusy())return;this.summaryInnings.set(innings);this.summaryBusy.set(true);this.summaryError.set('');this.highlights.set(null);
    try{const result=await this.api.summary(id,innings);if(epoch===this.epoch)this.highlights.set(result);}
    catch(e){if(epoch===this.epoch)this.summaryError.set(errorText(e,'Summary unavailable.'));}
    finally{if(epoch===this.epoch)this.summaryBusy.set(false);}
  }
  setTab(tab:Tab){this.tab.set(tab);if(tab==='summary'&&this.finishedInnings()>0&&this.summaryInnings()!==this.finishedInnings())void this.loadSummary();}
  async loadSubscriptions(){const user=this.auth.user()?.id,epoch=this.epoch;if(!user)return;try{const rows=await this.push.list();if(epoch===this.epoch&&this.auth.user()?.id===user)this.subscriptions.set(rows);}catch{}}
  async enablePush(){const id=this.match()?.id,epoch=this.epoch,user=this.auth.user()?.id;if(!id||!user||this.notifyBusy())return;this.notifyBusy.set(true);this.notifyError.set('');this.notifyInfo.set('');
    try{await this.push.subscribe(id);if(epoch===this.epoch&&user===this.auth.user()?.id){this.notifyInfo.set('Wicket alerts enabled for this browser.');await this.loadSubscriptions();}}
    catch(e){if(epoch===this.epoch)this.notifyError.set(errorText(e));}finally{if(epoch===this.epoch)this.notifyBusy.set(false);}
  }
  async removePush(id:string){const epoch=this.epoch;this.notifyBusy.set(true);this.notifyError.set('');this.notifyInfo.set('');try{await this.push.unsubscribe(id);if(epoch===this.epoch){this.notifyInfo.set('Subscription removed.');await this.loadSubscriptions();}}catch(e){if(epoch===this.epoch)this.notifyError.set(errorText(e));}finally{if(epoch===this.epoch)this.notifyBusy.set(false);}}
  voice(){
    if(this.listening()){this.recognition?.abort();return;}
    const Ctor=this.speechCtor();if(!Ctor)return;const epoch=this.epoch;
    try{const r=new Ctor();this.recognition=r;r.lang='en-IN';r.interimResults=false;
      r.onresult=e=>{if(epoch===this.epoch)this.question=e.results[0][0].transcript.slice(0,300);};
      r.onerror=e=>{if(epoch===this.epoch&&e.error!=='aborted')this.askError.set('Voice input unavailable: '+e.error+'. Type your question instead.');};
      r.onend=()=>{if(epoch===this.epoch)this.listening.set(false);};
      this.askError.set('');this.listening.set(true);r.start();
    }catch(e){this.listening.set(false);this.askError.set(errorText(e));}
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
    if(!id||q.length<3||q.length>300||this.askBusy()||!this.connected())return;
    this.askBusy.set(true);this.askError.set('');this.question=q;this.answer.set(null);
    try{const r=await this.api.ask(id,q);if(epoch===this.epoch)this.answer.set({question:q,answer:r.answer});}
    catch(e){if(epoch===this.epoch)this.askError.set(errorText(e,'Could not answer this question.'));}
    finally{if(epoch===this.epoch)this.askBusy.set(false);}
  }
  trackLeader(i:number,row:LeaderboardEntry){return i+':'+row.name;}
}
