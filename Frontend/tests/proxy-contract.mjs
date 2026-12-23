// Smoke-test the real Angular proxy using the separate contract fixture.
import assert from 'node:assert/strict';
import { WebSocket } from 'ws';
import { HubConnectionBuilder, HttpTransportType, LogLevel } from '@microsoft/signalr';
const base=process.env.FRONTEND_URL||'http://localhost:4200', fixture='http://localhost:5080';
const pause=()=>fetch(fixture+'/__test/pause');
const advance=(n)=>fetch(fixture+'/__test/advance?count='+n).then(r=>r.json());
// Avoid consuming response stream twice.
async function request(path,method='GET',data,token){
  const r=await fetch(base+path,{method,headers:{...(data?{'Content-Type':'application/json'}:{}),...(token?{Authorization:'Bearer '+token}:{})},body:data?JSON.stringify(data):undefined});
  return {status:r.status,data:r.status===204?null:await r.json()};
}
const socket=(since, expected)=>new Promise((resolve,reject)=>{
  const u=new URL('/ws',base);u.protocol='ws:';u.searchParams.set('matchId','demo');u.searchParams.set('since',String(since));const s=new WebSocket(u);
  const events=[];const timeout=setTimeout(()=>{s.close();reject(new Error('WebSocket timed out'));},6000);
  s.on('error',e=>{clearTimeout(timeout);reject(e);});
  s.on('message',buf=>{const b=JSON.parse(String(buf));if(b.type!=='ball')return;events.push(b);if(events.length===expected){clearTimeout(timeout);s.close();resolve(events);}});
});
await pause();
assert.deepEqual((await request('/api/health')).data,{status:'ok'});
assert.equal((await request('/api/matches')).data[0].id,'demo');
let all=(await request('/api/matches/demo/balls?since=0')).data.balls;let cursor=all.at(-1).seq;
await advance(3);
const missed=await socket(cursor,3);
assert.deepEqual(missed.map(b=>b.seq),[cursor+1,cursor+2,cursor+3]);
console.log('PASS API forwarding and /ws replay through Angular proxy');
const fan=(await request('/api/auth/signup','POST',{email:'proxy'+Date.now()+'@example.test',name:'Proxy Fan',password:'FixturePass1!'})).data;
assert.equal(fan.user.role,'Fan');assert(fan.token);
const latest=missed.at(-1);const pred={innings:latest.innings,over:latest.over+1,bucket:'6-10'};
assert.equal((await request('/api/matches/demo/predictions','POST',pred,fan.token)).status,201);
assert.equal((await request('/api/matches/demo/predictions','POST',pred,fan.token)).status,409);
assert.equal((await request('/api/matches/demo/simulate','POST',{count:1},fan.token)).status,403);
assert.equal((await request('/api/matches/demo/ask','POST',{question:'Who is the top scorer?'})).status,200);
assert((await request('/api/matches/demo/leaderboard')).data.some(r=>r.name==='Proxy Fan'));
console.log('PASS auth, prediction, duplicate conflict, role enforcement fixture, ask and leaderboard proxy');
const hub=new HubConnectionBuilder().withUrl(base+'/hubs/chat',{transport:HttpTransportType.WebSockets,skipNegotiation:true,accessTokenFactory:()=>fan.token,withCredentials:false}).configureLogging(LogLevel.Error).build();
try{
 await hub.start();await hub.invoke('JoinMatch','demo');
 const messagePromise=new Promise((resolve,reject)=>{const timeout=setTimeout(()=>reject(new Error('No SignalR chat message')),5000);hub.on('chat',msg=>{clearTimeout(timeout);resolve(msg);});});
 assert.equal((await request('/api/matches/demo/chat','POST',{text:'Hello from proxy test'},fan.token)).status,201);
 assert.equal((await messagePromise).text,'Hello from proxy test');
 assert.equal((await request('/api/matches/demo/chat','POST',{text:'BLOCK_TEST'},fan.token)).status,422);
 console.log('PASS authenticated SignalR chat forwarding and moderation response');
}finally{await hub.stop();}
