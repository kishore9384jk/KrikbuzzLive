// Real Backend V2 integration via reverse proxy. Use a disposable DB and supplied admin credentials.
import assert from 'node:assert/strict';
import {WebSocket} from 'ws';
import {HubConnectionBuilder,HttpTransportType,LogLevel} from '@microsoft/signalr';
import {applyBall,scoreFromSnapshot,overs} from '../src/app/models/score.models.ts';
const base=process.env.FRONTEND_URL||'http://localhost:4200';
async function call(route,method='GET',body,token,expected=200){
 const r=await fetch(base+route,{method,headers:{...(token?{Authorization:'Bearer '+token}:{}),...(body?{'Content-Type':'application/json'}:{})},body:body?JSON.stringify(body):undefined});
 const raw=await r.text();const value=raw?JSON.parse(raw):null;assert.equal(r.status,expected,route+' '+JSON.stringify(value));return value;
}
assert.deepEqual(await call('/api/health'),{status:'ok'});
const fan=await call('/api/auth/signup','POST',{email:'v2-'+Date.now()+'@example.test',name:'V2 Contract Fan',password:'ContractFan1!'},undefined,201);
const admin=await call('/api/auth/login','POST',{email:process.env.TEST_ADMIN_EMAIL,password:process.env.TEST_ADMIN_PASSWORD});
assert.equal(fan.user.role,'Fan');assert.equal(admin.user.role,'Admin');
await call('/api/admin/overview','GET',undefined,fan.token,403);
await call('/api/admin/overview','GET',undefined,admin.token);
await call('/api/admin/ai-status','GET',undefined,admin.token);
let teams=await call('/api/teams');
const team=await call('/api/teams','POST',{name:'Contract Titans '+Date.now(),shortName:'TIT',country:'India',players:Array.from({length:11},(_,i)=>'Contract Player '+(i+1))},admin.token,201);
assert.equal(team.players.length,11);
const m=await call('/api/matches','POST',{name:'V2 contract fixture',teamAId:team.id,teamBId:teams[0].id,oversPerInnings:1,startTime:new Date(Date.now()+60000).toISOString(),autoSimulate:false},admin.token,201);
const path='/api/matches/'+m.id;
await call(path+'/control','POST',{action:'start'},fan.token,403);
await call(path+'/control','POST',{action:'start'},admin.token);
await call(path+'/predictions','POST',{innings:1,over:1,bucket:'6-10'},fan.token,201);
await call(path+'/predictions','POST',{innings:1,over:1,bucket:'6-10'},fan.token,409);
const snap=await call(path+'/snapshot');assert.equal(snap.lastSeq,0);
const data={runs:1,extras:0,extraType:'None',wicket:false,wicketType:null,dismissedPlayerId:null,batsmanId:team.players[0].id,bowlerId:teams[0].players[10].id};
for(let i=0;i<6;i++)await call(path+'/balls','POST',data,admin.token,201);
const balls=(await call(path+'/balls?since=0')).balls;assert.equal(balls.length,6);
let state=scoreFromSnapshot(snap);for(const b of balls)state=applyBall(state,b,m);
const board=await call(path+'/snapshot');assert.equal(state.seq,board.lastSeq);assert.equal(state.innings[1].runs,6);assert.equal(overs(state.innings[1].legal),'1.0');
const settled=await call(path+'/leaderboard');assert.equal(settled[0].totalPoints,10);
const summary=await call(path+'/innings/1/summary');assert.equal(summary.highlights.length,3);
await call(path+'/ask','POST',{question:'What is the current score?'});
await call(path+'/control','POST',{action:'resume'},admin.token);await call(path+'/control','POST',{action:'pause'},admin.token);
const wsurl=new URL('/ws?matchId='+m.id+'&since=0',base);wsurl.protocol='ws:';
const replay=await new Promise((resolve,reject)=>{const ws=new WebSocket(wsurl),seq=[];const timeout=setTimeout(()=>{ws.close();reject(Error('replay timeout'));},8000);ws.on('error',reject);ws.on('message',raw=>{const b=JSON.parse(raw.toString());if(b.type==='ball')seq.push(b.seq);if(seq.length===6){clearTimeout(timeout);ws.close();resolve(seq);}})});
assert.deepEqual(replay,[1,2,3,4,5,6]);
const hub=new HubConnectionBuilder().withUrl(base+'/hubs/chat',{transport:HttpTransportType.WebSockets,skipNegotiation:true,accessTokenFactory:()=>fan.token}).configureLogging(LogLevel.Error).build();
try{await hub.start();await hub.invoke('JoinMatch',m.id);assert.deepEqual(await call(path+'/chat','GET',undefined,fan.token),[]);await call(path+'/chat','POST',{text:'Hello from V2 contract test'},fan.token,503);}finally{await hub.stop();}
const push=await call('/api/push/config');assert.equal(push.enabled,false);
assert.deepEqual(await call('/api/push/subscriptions','GET',undefined,fan.token),[]);
console.log('PASS real Backend V2: proxy, JWT/roles, team + match creation, manual balls, scoring, lock/points, snapshot and replay, summary, Ask, chat hub/history/fail-closed moderation, push configuration');
