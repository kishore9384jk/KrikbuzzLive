// Local CONTRACT TEST FIXTURE ONLY. Not the real ASP.NET backend and never used by production.
import http from 'node:http';
import { WebSocketServer } from 'ws';
import { randomUUID } from 'node:crypto';

const match={id:'demo',name:'Comets v Falcons (Demo)',status:'Live',currentInnings:1,teamAId:1,teamBId:2,oversPerInnings:20,autoSimulate:true,startTime:new Date().toISOString()};
const teams=[{id:1,name:'Coastal Comets',shortName:'COM',country:'Fictional',players:['Arun Vale','Bala Reef','Chet Marlow','Dev Anchor','Eli Brook'].map((name,i)=>({id:i+1,name,role:'Batter'}))},{id:2,name:'Summit Falcons',shortName:'FAL',country:'Fictional',players:['Liam Crest','Mani Ridge','Nikhil Peak','Omar Slate','Pavan Cliff'].map((name,i)=>({id:i+12,name,role:'Bowler'}))}];
const users=new Map([['admin@example.test',{id:'admin',name:'Administrator',email:'admin@example.test',role:'Admin',password:'AdminPass1!'}]]);
const tokens=new Map(), refresh=new Map(), predictions=new Map(), balls=[], messages=[], chatTimes=new Map();
let legal=0,paused=false;
const rs='\x1e';
const ws=new WebSocketServer({noServer:true}); const rawSockets=new Set(); const chatSockets=new Set();
function issue(user){const token=randomUUID(),refreshToken=randomUUID();tokens.set(token,user);refresh.set(refreshToken,user);const {password,...publicUser}=user;return {token,refreshToken,user:publicUser,expiresAt:new Date(Date.now()+900000).toISOString()};}
function addBall(){
  const seq=balls.length+1, over=Math.floor(legal/6)+1, ball=legal%6+1;
  const pattern=[1,4,0,1,6,2,0,1,4,0,2,1];const wide=seq%9===0, noBall=seq%13===0;
  const runs=wide?0:pattern[(seq-1)%pattern.length];const wicket=seq%17===0&&!wide&&!noBall;
  const b={type:'ball',seq,matchId:'demo',innings:match.currentInnings,over,ball,runs:wicket?0:runs,extras:wide||noBall?1:0,extraType:wide?'Wide':noBall?'NoBall':'None',isLegalDelivery:!wide&&!noBall,wicket,wicketType:wicket?'Caught':null,batsmanId:seq%2?1:2,bowlerId:12+(over%2),dismissedPlayerId:wicket?2:null,commentary:wicket?'OUT! A breakthrough.':wide?'Wide ball, 1 added to the total.':runs===4?'FOUR! Finds the boundary.':runs===6?'SIX! Over the ropes.':runs===0?'Dot ball.':runs+' run(s) taken.',createdAt:new Date().toISOString()};
  balls.push(b);if(b.isLegalDelivery)legal++;
  if(b.isLegalDelivery&&legal%6===0){const total=balls.filter(x=>x.innings===b.innings&&x.over===over).reduce((s,x)=>s+x.runs+x.extras,0);const bucket=total<=5?'0-5':total<=10?'6-10':'11+';for(const p of predictions.values())if(p.innings===b.innings&&p.over===over){p.isScored=true;p.points=p.bucket===bucket?10:Math.abs(['0-5','6-10','11+'].indexOf(p.bucket)-['0-5','6-10','11+'].indexOf(bucket))===1?3:0;}}
  for(const s of rawSockets)if(s.readyState===1)s.send(JSON.stringify(b));
  if(legal===120){legal=0;match.currentInnings++;}
  return b;
}
for(let i=0;i<9;i++)addBall();
const json=(res,code,data)=>{res.writeHead(code,{'Content-Type':'application/json'});res.end(JSON.stringify(data));};
const bad=(res,code,detail)=>json(res,code,{status:code,title:'Request failed',detail});
const body=async(req)=>{let raw='';for await(const c of req)raw+=c;return raw?JSON.parse(raw):{};};
const auth=req=>tokens.get((req.headers.authorization||'').replace(/^Bearer /,''));
const server=http.createServer(async(req,res)=>{
 try{
  const u=new URL(req.url,'http://localhost'); const p=u.pathname, method=req.method;
  if(p==='/api/health')return json(res,200,{status:'ok'});
  if(p==='/api/matches'&&method==='GET')return json(res,200,[match]);
  if(p==='/api/teams')return json(res,200,teams);
  if(p==='/api/matches/demo'||p==='/api/matches/demo/snapshot'){
    const bs=balls.filter(b=>b.innings===match.currentInnings);
    const bat=Object.values(bs.reduce((m,b)=>{const x=m[b.batsmanId]??={playerId:b.batsmanId,name:'Fixture batter',runs:0,balls:0,fours:0,sixes:0,isOut:false,dismissal:null};x.runs+=b.runs;x.balls+=Number(b.extraType!=='Wide');x.fours+=Number(b.runs===4);x.sixes+=Number(b.runs===6);return m;},{}));
    const bowl=Object.values(bs.reduce((m,b)=>{const x=m[b.bowlerId]??={playerId:b.bowlerId,name:'Fixture bowler',legal:0,runs:0,wickets:0};x.legal+=Number(b.isLegalDelivery);x.runs+=b.runs+(b.isLegalDelivery?0:b.extras);x.wickets+=Number(b.wicket);return m;},{})).map(x=>({...x,overs:Math.floor(x.legal/6)+'.'+x.legal%6}));
    const board={match,innings:[{inningsNumber:match.currentInnings,battingTeam:teams[0].name,runs:bs.reduce((n,b)=>n+b.runs+b.extras,0),wickets:bs.filter(b=>b.wicket).length,legalBalls:legal,overs:Math.floor(legal/6)+'.'+legal%6,extras:{total:bs.reduce((n,b)=>n+b.extras,0)},batting:bat,bowling:bowl,currentOver:bs.filter(b=>b.over===bs.at(-1)?.over)}]};
    return json(res,200,p.endsWith('snapshot')?{matchId:'demo',lastSeq:balls.length,savedAt:new Date().toISOString(),scoreboard:board}:board);
  }
  if(p==='/api/admin/overview'&&auth(req)?.role==='Admin')return json(res,200,{teams:2,players:10,fans:users.size-1,admins:1,scheduled:0,live:1,completed:0,balls:balls.length,predictions:predictions.size,chatMessages:messages.length,pendingCommentary:0,completedCommentary:balls.length,pushSubscriptions:0});
  if(p==='/api/admin/ai-status'&&auth(req)?.role==='Admin')return json(res,200,{provider:'Fixture',fallbackProvider:'',backgroundEnabled:false,groqConfigured:false,geminiConfigured:false,groq:{},gemini:{}});
  if(p==='/api/push/subscriptions'&&auth(req))return json(res,200,[]);
  if(p==='/api/push/config')return json(res,200,{enabled:false,publicKey:null});
  if(p==='/api/matches/demo/balls')return json(res,200,{balls:balls.filter(b=>b.seq>Number(u.searchParams.get('since')||0))});
  if(p==='/api/auth/signup'){
    const b=await body(req);if(users.has(b.email))return bad(res,409,'Email in use');
    const user={id:randomUUID(),name:b.name,email:b.email,password:b.password,role:'Fan'};users.set(b.email,user);return json(res,201,issue(user));
  }
  if(p==='/api/auth/login'){const b=await body(req),user=users.get(b.email);return user&&user.password===b.password?json(res,200,issue(user)):bad(res,401,'Invalid credentials');}
  if(p==='/api/auth/refresh'){const b=await body(req),user=refresh.get(b.refreshToken);if(!user)return bad(res,401,'Invalid refresh token');refresh.delete(b.refreshToken);return json(res,200,issue(user));}
  if(p==='/api/auth/logout'){const b=await body(req);refresh.delete(b.refreshToken);res.writeHead(204);return res.end();}
  if(p==='/api/matches/demo/ask'){const b=await body(req);return json(res,200,{answer:b.question.toLowerCase().includes('top scorer')?'Leading with '+balls.filter(b=>b.batsmanId===1).reduce((s,b)=>s+b.runs,0)+' runs: Arun Vale.':"I can't answer that from the available match data."});}
  if(p==='/api/matches/demo/leaderboard'){
    const totals=new Map();for(const pred of predictions.values()){const row=totals.get(pred.userId)||{name:pred.userName,totalPoints:0,correctPredictions:0,totalPredictions:0};row.totalPoints+=pred.points;row.correctPredictions+=Number(pred.points===10);row.totalPredictions++;totals.set(pred.userId,row);}
    return json(res,200,[...totals.values()].sort((a,b)=>b.totalPoints-a.totalPoints).map((r,i)=>({rank:i+1,...r})));
  }
  if(p==='/api/matches/demo/predictions'){
    const user=auth(req),b=await body(req);if(!user)return bad(res,401,'No token');if(user.role!=='Fan')return bad(res,403,'Fans only');
    const key=user.id+':'+b.innings+':'+b.over;if(predictions.has(key)||balls.some(x=>x.innings===b.innings&&x.over>=b.over))return bad(res,409,'Over already started or prediction exists.');
    const pred={id:predictions.size+1,matchId:'demo',...b,points:0,isScored:false,userId:user.id,userName:user.name};predictions.set(key,pred);return json(res,201,pred);
  }
  if(p==='/api/matches/demo/chat'&&method==='GET')return auth(req)?json(res,200,messages):bad(res,401,'No token');
  if(p==='/api/matches/demo/chat'){
    const user=auth(req),b=await body(req);if(!user)return bad(res,401,'No token');
    const now=Date.now(),times=(chatTimes.get(user.id)||[]).filter(t=>now-t<10000);if(times.length>=5)return bad(res,429,'Rate limited');times.push(now);chatTimes.set(user.id,times);
    if(b.text.includes('BLOCK_TEST'))return bad(res,422,'Moderation blocked message');
    const msg={id:messages.length+1,matchId:'demo',userName:user.name,text:b.text,createdAt:new Date().toISOString()};messages.push(msg);for(const s of chatSockets)if(s.joined&&s.readyState===1)s.send(JSON.stringify({type:1,target:'chat',arguments:[msg]})+rs);return json(res,201,msg);
  }
  if(p==='/api/matches/demo/simulate'){const user=auth(req),b=await body(req);if(!user)return bad(res,401,'No token');if(user.role!=='Admin')return bad(res,403,'Admins only');return json(res,200,{balls:Array.from({length:b.count},addBall)});}
  // Fixture controls are deliberately outside /api and are only accessible via backend port.
  if(p==='/__test/pause'){paused=true;return json(res,200,{paused});}
  if(p==='/__test/resume'){paused=false;return json(res,200,{paused});}
  if(p==='/__test/advance'){const count=Number(u.searchParams.get('count')||1);return json(res,200,{balls:Array.from({length:count},addBall)});}
  if(p==='/__test/drop'){for(const s of rawSockets)s.terminate();return json(res,200,{ok:true});}
  if(p==='/__test/state')return json(res,200,{seq:balls.length,legal,runs:balls.filter(x=>x.innings===match.currentInnings).reduce((s,b)=>s+b.runs+b.extras,0)});
  return bad(res,404,'Not found');
 }catch(e){return bad(res,500,String(e));}
});
server.on('upgrade',(req,socket,head)=>{
 const u=new URL(req.url,'http://localhost');
 if(u.pathname==='/ws'&&u.searchParams.get('matchId')==='demo')ws.handleUpgrade(req,socket,head,s=>{
   rawSockets.add(s);s.on('close',()=>rawSockets.delete(s));for(const b of balls.filter(b=>b.seq>Number(u.searchParams.get('since')||0)))s.send(JSON.stringify(b));
 });
 else if(u.pathname==='/hubs/chat'&&tokens.has(u.searchParams.get('access_token') || (req.headers.authorization || '').replace(/^Bearer /, '')))ws.handleUpgrade(req,socket,head,s=>{
   chatSockets.add(s);s.on('close',()=>chatSockets.delete(s));let handshake=false;
   s.on('message',data=>{for(const part of String(data).split(rs).filter(Boolean)){const m=JSON.parse(part);if(!handshake){handshake=true;s.send('{}'+rs);continue;}if(m.type===1&&m.target==='JoinMatch'){s.joined=true;s.send(JSON.stringify({type:3,invocationId:m.invocationId})+rs);}}});
 });else{socket.write('HTTP/1.1 401 Unauthorized\r\n\r\n');socket.destroy();}
});
setInterval(()=>{if(!paused)addBall();},2000);
setInterval(()=>{for(const s of chatSockets)if(s.readyState===1)s.send('{"type":6}'+rs);},10000);
server.listen(5080,()=>console.log('Contract fixture listening at http://localhost:5080 (mock, not production)'));
