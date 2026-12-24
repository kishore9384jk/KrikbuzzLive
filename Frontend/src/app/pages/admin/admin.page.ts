import { Component, inject, signal, computed, OnInit, OnDestroy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { MatchesService } from '../../services/matches.service';
import { AdminService } from '../../services/admin.service';
import { errorText } from '../../services/errors';
import type { AdminOverview,AiStatus,Match,Team,CreateTeam,CreateMatch,BallInput,Scoreboard,Role } from '../../models/api.models';
type Tab='overview'|'matches'|'teams'|'operations';
const localDate=(date:Date)=>new Date(date.getTime()-date.getTimezoneOffset()*60000).toISOString().slice(0,16);
const newTeam=():CreateTeam=>({name:'',shortName:'',country:'',players:Array(11).fill('')});
const newMatch=():CreateMatch=>({name:'',teamAId:0,teamBId:0,oversPerInnings:20,startTime:localDate(new Date(Date.now()+5*60000)),autoSimulate:true});
const newBall=():BallInput=>({runs:0,extras:0,extraType:'None',wicket:false,wicketType:null,dismissedPlayerId:null,batsmanId:0,bowlerId:0,commentary:null});
@Component({imports:[FormsModule,RouterLink,DatePipe,DecimalPipe],templateUrl:'./admin.page.html'})
export class AdminPage implements OnInit,OnDestroy{
  private api=inject(MatchesService);private admin=inject(AdminService);
  tab=signal<Tab>('overview');tabs:{id:Tab;label:string;icon:string}[]=[{id:'overview',label:'Overview',icon:'▦'},{id:'matches',label:'Matches',icon:'◉'},{id:'teams',label:'Teams & squads',icon:'♟'},{id:'operations',label:'AI & access',icon:'⚙'}];
  matches=signal<Match[]>([]);teams=signal<Team[]>([]);overview=signal<AdminOverview|null>(null);ai=signal<AiStatus|null>(null);
  loading=signal(true);busy=signal(false);error=signal('');result=signal('');detailError=signal('');
  selected=signal<Match|null>(null);board=signal<Scoreboard|null>(null);
  teamForm=newTeam();matchForm=newMatch();ballForm=newBall();editName='';editStart='';count=1;roleId='';role:Role='Fan';search=signal('');filter=signal('All');
  filtered=computed(()=>this.matches().filter(m=>(this.filter()==='All'||m.status===this.filter())&&m.name.toLowerCase().includes(this.search().trim().toLowerCase())));
  metrics=computed(()=>{const o=this.overview();return o?[{label:'Live matches',value:o.live,detail:o.scheduled+' scheduled',icon:'◉'},{label:'Registered fans',value:o.fans,detail:o.admins+' admins',icon:'♟'},{label:'Deliveries recorded',value:o.balls,detail:o.predictions+' predictions',icon:'◈'},{label:'AI commentary',value:o.completedCommentary,detail:o.pendingCommentary+' pending',icon:'✦'}]:[];});
  activeInnings=computed(()=>this.board()?.innings.find(i=>i.inningsNumber===this.board()?.match.currentInnings));
  batters=computed(()=>{const m=this.board()?.match;if(!m)return [];return (this.team(m.currentInnings%2?m.teamAId:m.teamBId)?.players??[]).filter(p=>!this.activeInnings()?.batting.some(b=>b.playerId===p.id&&b.isOut));});
  bowlers=computed(()=>{const m=this.board()?.match;if(!m)return [];return this.team(m.currentInnings%2?m.teamBId:m.teamAId)?.players??[];});
  private detailEpoch=0;private destroyed=false;
  ngOnInit(){void this.load();}
  ngOnDestroy(){this.destroyed=true;this.detailEpoch++;}
  team(id:number){return this.teams().find(t=>t.id===id);}
  switch(tab:Tab){this.tab.set(tab);this.error.set('');this.result.set('');}
  async load(){this.loading.set(true);this.error.set('');try{
    const [m,t,o,a]=await Promise.all([this.api.list(),this.api.teams(),this.admin.overview(),this.admin.aiStatus()]);
    if(this.destroyed)return;this.matches.set(m);this.teams.set(t);this.overview.set(o);this.ai.set(a);
    const id=this.selected()?.id;if(id)this.selected.set(m.find(x=>x.id===id)??null);
  }catch(e){this.error.set(errorText(e));}finally{this.loading.set(false);}}
  private async action(fn:()=>Promise<string>){if(this.busy())return;this.busy.set(true);this.error.set('');this.result.set('');
    try{this.result.set(await fn());await this.load();}
    catch(e){this.error.set(errorText(e));}finally{this.busy.set(false);}
  }
  createTeam(){void this.action(async()=>{const created=await this.admin.createTeam({...this.teamForm,name:this.teamForm.name.trim(),shortName:this.teamForm.shortName.trim(),country:this.teamForm.country.trim(),players:this.teamForm.players.map(n=>n.trim())});this.teamForm=newTeam();return created.name+' created with 11 players.';});}
  createMatch(){void this.action(async()=>{if(this.matchForm.teamAId===this.matchForm.teamBId)throw Error('Choose two different teams.');const m=await this.admin.createMatch({...this.matchForm,name:this.matchForm.name.trim(),startTime:new Date(this.matchForm.startTime).toISOString()});this.matchForm=newMatch();await this.select(m);return m.name+' scheduled.';});}
  async select(m:Match){this.selected.set(m);this.editName=m.name;this.editStart=localDate(new Date(m.startTime));this.board.set(null);this.detailError.set('');this.ballForm=newBall();const epoch=++this.detailEpoch;
    try{const b=await this.api.scoreboard(m.id);if(epoch!==this.detailEpoch)return;this.board.set(b);this.selected.set(b.match);this.ballForm.batsmanId=this.batters()[0]?.id??0;const last=this.activeInnings()?.currentOver.at(-1);this.ballForm.bowlerId=last&&(this.activeInnings()!.legalBalls%6!==0||!last.isLegalDelivery)?last.bowlerId:this.bowlers().find(p=>p.id!==last?.bowlerId)?.id??0;}
    catch(e){if(epoch===this.detailEpoch)this.detailError.set(errorText(e));}
  }
  edit(){const m=this.selected();if(!m)return;void this.action(async()=>{const updated=await this.admin.updateMatch(m.id,{name:this.editName.trim(),status:m.status,startTime:new Date(this.editStart).toISOString()});await this.select(updated);return 'Match details saved.';});}
  control(action:'start'|'pause'|'resume'){const m=this.selected();if(!m)return;void this.action(async()=>{const r=await this.admin.control(m.id,action);await this.select(r);return action==='pause'?'Automatic deliveries paused.':action==='resume'?'Automatic deliveries running.':'Match started.';});}
  simulate(){const m=this.selected();if(!m||!Number.isInteger(this.count)||this.count<1||this.count>30)return;void this.action(async()=>{const r=await this.api.simulate(m.id,this.count);await this.select(m);return r.balls.length+' deliveries recorded.';});}
  manual(){const m=this.selected();if(!m)return;void this.action(async()=>{const f={...this.ballForm};if(!f.wicket){f.wicketType=null;f.dismissedPlayerId=null;}else if(!f.dismissedPlayerId)f.dismissedPlayerId=f.batsmanId;const b=await this.admin.ball(m.id,f);await this.select(m);return 'Delivery #'+b.seq+' recorded.';});}
  extraChanged(){if(this.ballForm.extraType==='None')this.ballForm.extras=0;else{this.ballForm.extras=Math.max(1,this.ballForm.extras);if(this.ballForm.extraType!=='NoBall')this.ballForm.runs=0;}}
  changeRole(){void this.action(async()=>{await this.admin.changeRole(this.roleId.trim(),this.role);this.roleId='';return 'Role updated. The user must sign in again to obtain a new token.';});}
  statusValue(provider:Record<string,unknown>,key:string){return provider[key]??'—';}
}
