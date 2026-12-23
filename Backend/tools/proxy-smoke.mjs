// Optional Node 24 smoke probe through the running Angular proxy (default port 4200).
// Creates a synthetic test fan and a prediction. Use only a dedicated test database.
import assert from 'node:assert/strict';
const base=process.env.FRONTEND_URL||'http://localhost:4200';
async function call(path,body,token) {
  const response=await fetch(base+path, {
    method:body?'POST':'GET', headers:{...(body?{'Content-Type':'application/json'}:{}),...(token?{Authorization:'Bearer '+token}:{})},
    body:body?JSON.stringify(body):undefined
  });
  const raw=await response.text();
  let data=null;
  if(raw) { try { data=JSON.parse(raw); } catch { throw new Error(path+' returned non-JSON (HTTP '+response.status+')'); } }
  return {status:response.status,data};
}
assert.deepEqual((await call('/api/health')).data,{status:'ok'});
const fan=await call('/api/auth/signup',{email:'proxy'+Date.now()+'@integration.test',name:'Integration Fan',password:'FixtureFan1!'});
assert.equal(fan.status,201); assert.equal(fan.data.user.role,'Fan');
const current=await call('/api/matches/demo');
assert.equal(current.status,200);
const inning=current.data.innings.at(-1);
const next=inning.currentOver.length?inning.currentOver.at(-1).over+1:1;
const target=next<=current.data.match.oversPerInnings?{innings:inning.inningsNumber,over:next}:{innings:inning.inningsNumber+1,over:1};
const result=await call('/api/matches/demo/predictions',{...target,bucket:'6-10'},fan.data.token);
assert.equal(result.status,201);
assert.equal((await call('/api/matches/demo/leaderboard')).status,200);
assert.equal((await call('/api/matches/demo/ask',{question:'Who is the top scorer?'})).status,200);
assert.equal((await call('/api/matches/demo/simulate',{count:1},fan.data.token)).status,403);
const chat=await call('/api/matches/demo/chat',{text:'Hello fans'},fan.data.token);
assert([201,503].includes(chat.status),'Unexpected chat status '+chat.status);
console.log('PASS real API through Angular proxy: health, signup, prediction, leaderboard, Ask, fan denied admin, chat status '+chat.status);
if(process.env.TEST_ADMIN_EMAIL&&process.env.TEST_ADMIN_PASSWORD) {
  const admin=await call('/api/auth/login',{email:process.env.TEST_ADMIN_EMAIL,password:process.env.TEST_ADMIN_PASSWORD});
  assert.equal(admin.status,200);assert.equal(admin.data.user.role,'Admin');
  assert.equal((await call('/api/matches/demo/simulate',{count:2},admin.data.token)).status,200);
  console.log('PASS admin login and simulation through Angular proxy.');
}
