import { test } from 'node:test';
import assert from 'node:assert/strict';
import { applyBall, emptyScore, overs, runRate, nextPrediction, ballLabel, bucketFor } from '../src/app/models/score.models.ts';
const match={id:'demo',oversPerInnings:2};
const make=(seq,props={})=>({type:'ball',seq,matchId:'demo',innings:1,over:1,ball:seq,runs:0,extras:0,extraType:'None',isLegalDelivery:true,wicket:false,wicketType:null,batsmanId:1,bowlerId:12,dismissedPlayerId:null,createdAt:new Date().toISOString(),commentary:null,...props});
const add=(state,b)=>applyBall(state,b,match);
test('runs include extras; wides and no-balls never advance overs',()=>{
  let s=emptyScore();
  s=add(s,make(1,{runs:4}));
  s=add(s,make(2,{extras:1,extraType:'Wide',isLegalDelivery:false}));
  s=add(s,make(3,{runs:2,extras:1,extraType:'NoBall',isLegalDelivery:false}));
  assert.equal(s.innings[1].runs,8);
  assert.equal(overs(s.innings[1].legal),'0.1');
  assert.equal(runRate(s.innings[1]),'48.00');
  assert.equal(s.innings[1].batting[1].balls,2);
  assert.equal(s.innings[1].bowling[12].runs,8);
});
test('duplicate sequences are ignored and missing sequence fails closed',()=>{
  const s=add(emptyScore(),make(1,{runs:6}));
  assert.equal(add(s,make(1,{runs:6})),s);
  assert.throws(()=>add(s,make(3)),/Sequence gap/);
  assert.equal(add(s,make(2)).seq,2);
});
test('replay after disconnect produces exactly the same score',()=>{
  const history=Array.from({length:8},(_,i)=>make(i+1,{runs:i%4,over:i<6?1:2,ball:i%6+1}));
  const full=history.reduce(add,emptyScore());
  const checkpoint=history.slice(0,3).reduce(add,emptyScore());
  const resumed=history.slice(2).reduce(add,checkpoint);
  assert.deepEqual(resumed,full);
});
test('over selection locks when even an illegal first delivery arrives',()=>{
  const s=emptyScore();
  assert.deepEqual(nextPrediction(s,2,true),{innings:1,over:1});
  const started=add(s,make(1,{extraType:'Wide',extras:1,isLegalDelivery:false}));
  assert.deepEqual(nextPrediction(started,2,true),{innings:1,over:2});
  const last=add(started,make(2,{over:2}));
  assert.deepEqual(nextPrediction(last,2,true),{innings:2,over:1});
});
test('innings rollover, target, and match completion without resetting seq',()=>{
  let s=emptyScore();
  const short={id:'demo',oversPerInnings:1};
  for(let i=1;i<=6;i++)s=applyBall(s,make(i,{runs:1}),short);
  assert.equal(s.current,2); assert.equal(s.innings[1].runs,6);
  s=applyBall(s,make(7,{innings:2,runs:6}),short);
  s=applyBall(s,make(8,{innings:2,runs:1}),short);
  assert.equal(s.current,3);assert.equal(s.seq,8);assert.equal(s.innings[2].runs,7);
  const final=applyBall({...s,current:2,completed:false,seq:7,innings:{1:s.innings[1],2:{...s.innings[2],runs:6,legal:1}}},make(8,{matchId:'normal',innings:2,runs:1}),{id:'normal',oversPerInnings:1});
  assert.equal(final.completed,true);assert.equal(nextPrediction(final,1,false),null);
});
test('run-out credits no wicket to bowler, dismissal applied to correct batter',()=>{
  const s=add(emptyScore(),make(1,{wicket:true,wicketType:'RunOut',dismissedPlayerId:2}));
  assert.equal(s.innings[1].wickets,1);assert.equal(s.innings[1].batting[2].out,true);assert.equal(s.innings[1].bowling[12].wickets,0);
});
test('bucket boundaries and illegal delivery labels',()=>{
 assert.equal(bucketFor(5),'0-5');assert.equal(bucketFor(6),'6-10');assert.equal(bucketFor(10),'6-10');assert.equal(bucketFor(11),'11+');assert.equal(ballLabel(make(1,{runs:4,extras:1,extraType:'NoBall'})),'5Nb');
});
test('snapshot + missed deliveries matches full replay, with no double-counting', async()=>{
 const {scoreFromSnapshot}=await import('../src/app/models/score.models.ts');
 const first=make(1,{runs:4}), second=make(2,{extraType:'Wide',extras:1,isLegalDelivery:false});
 const snap={matchId:'demo',lastSeq:2,savedAt:new Date().toISOString(),scoreboard:{match:{...match,currentInnings:1,status:'Live'},innings:[{inningsNumber:1,runs:5,wickets:0,legalBalls:1,extras:{total:1},currentOver:[first,second],batting:[{playerId:1,runs:4,balls:1,fours:1,sixes:0,isOut:false,dismissal:null}],bowling:[{playerId:12,overs:'0.1',runs:5,wickets:0}]}]}};
 const state=scoreFromSnapshot(snap);
 assert.equal(state.seq,2);assert.equal(state.innings[1].runs,5);assert.equal(state.innings[1].bowling[12].legal,1);
 assert.equal(applyBall(state,second,match),state);
 const next=make(3,{runs:2});
 const resumed=applyBall(state,next,match);
 const all=[first,second,next].reduce(add,emptyScore());
 assert.equal(resumed.innings[1].runs,all.innings[1].runs);assert.equal(resumed.innings[1].legal,all.innings[1].legal);
 assert.equal(resumed.innings[1].bowling[12].runs,all.innings[1].bowling[12].runs);
 assert.throws(()=>applyBall(state,make(4),match),/Sequence gap/);
});
