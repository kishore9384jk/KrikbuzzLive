// Run against the REAL API (or a deployed reverse proxy): API_URL=https://... npm run test:live
// Read-only, no account creation; 50 clients, three common deliveries, replay after disconnect.
import { WebSocket } from 'ws';
import assert from 'node:assert/strict';
const base=process.env.API_URL||'http://localhost:5080';
const count=Number(process.env.CLIENTS||50);
const matchId='demo';
const http=async(path)=>{const r=await fetch(new URL(path,base));assert(r.ok,'HTTP '+r.status+' '+path);return r.json();};
assert.equal((await http('/api/health')).status,'ok');
assert((await http('/api/matches')).some(m=>m.id===matchId),'Missing demo');
const history=(await http('/api/matches/demo/balls?since=0')).balls;
const cursor=history.at(-1)?.seq??0;
const peers=[];
function open(since) {
  const url=new URL('/ws',base);url.protocol=url.protocol==='https:'?'wss:':'ws:';url.searchParams.set('matchId',matchId);url.searchParams.set('since',String(since));
  const ws=new WebSocket(url),events=new Map();let last=since;let error;
  ws.on('message',raw=>{try{const b=JSON.parse(raw.toString());if(b.type!=='ball')return;assert.equal(b.seq,last+1,'Non-contiguous seq');last=b.seq;events.set(b.seq,{at:Date.now(),created:Date.parse(b.createdAt)});}catch(e){error=e;}});
  ws.on('error',e=>error=e);
  return {ws,events,get last(){return last},get error(){return error}};
}
const waitFor=async(check,ms=15000)=>{const deadline=Date.now()+ms;while(Date.now()<deadline){for(const p of peers)if(p.error)throw p.error;if(check())return;await new Promise(r=>setTimeout(r,100));}throw new Error('Timed out waiting for live deliveries');};
try {
  for(let i=0;i<count;i++)peers.push(open(cursor));
  await waitFor(()=>peers.every(p=>p.ws.readyState===WebSocket.OPEN));
  // Only measure delivery times for balls arriving after every socket is open.
  const threshold=Math.max(...peers.map(p=>p.last))+1;
  await waitFor(()=>peers.every(p=>p.events.has(threshold+2)),20000);
  let maxLag=0,maxSpread=0;
  for(let seq=threshold;seq<threshold+3;seq++){
    const received=peers.map(p=>p.events.get(seq));assert(received.every(Boolean),'Missing delivery '+seq);
    const at=received.map(x=>x.at);maxSpread=Math.max(maxSpread,Math.max(...at)-Math.min(...at));
    for(const r of received)if(Number.isFinite(r.created))maxLag=Math.max(maxLag,r.at-r.created);
  }
  console.log(count+' clients, 3 common balls, maximum arrival spread '+maxSpread+' ms; max createdAt-to-arrival '+maxLag+' ms (requires synchronized clocks).');
  assert(maxSpread<1000,'Fan-out arrival spread exceeded 1s');
  assert(maxLag<1000,'CreatedAt-to-delivery lag exceeded 1s (check clock synchronization)');
  const victim=peers.pop();const last=victim.last;victim.ws.close();
  await waitFor(()=>peers.every(p=>p.last>=last+3),20000);
  const recovered=open(last);peers.push(recovered);
  await waitFor(()=>recovered.events.has(last+3),10000);
  assert([...recovered.events.keys()].slice(0,3).every((seq,i)=>seq===last+i+1));
  console.log('PASS ordered reconnect replay: '+(last+1)+'…'+(last+3));
}finally{for(const p of peers)p.ws.close();}
