import type { Ball, Bucket, Match, Snapshot } from './api.models';
export interface Batter { id: number; runs: number; balls: number; fours: number; sixes: number; out: boolean; dismissal?: string }
export interface Bowler { id: number; legal: number; runs: number; wickets: number }
export interface Innings { number: number; runs: number; wickets: number; legal: number; extras: number; batting: Record<number, Batter>; bowling: Record<number, Bowler>; currentOver: Ball[] }
export interface ScoreState { seq: number; current: number; innings: Record<number, Innings>; completed: boolean; recent: Ball[] }
export const blankInnings = (number: number): Innings => ({ number, runs: 0, wickets: 0, legal: 0, extras: 0, batting: {}, bowling: {}, currentOver: [] });
export const emptyScore = (): ScoreState => ({ seq: 0, current: 1, innings: {}, completed: false, recent: [] });
export const overs = (legal: number) => Math.floor(legal / 6) + '.' + legal % 6;
export const runRate = (s: Innings) => s.legal ? (s.runs * 6 / s.legal).toFixed(2) : '0.00';
export const ballLabel = (b: Ball) => b.wicket ? 'W' : b.extraType === 'Wide' ? b.extras + 'Wd' : b.extraType === 'NoBall' ? (b.runs + b.extras) + 'Nb' : b.extraType === 'Bye' ? b.extras + 'B' : b.extraType === 'LegBye' ? b.extras + 'Lb' : String(b.runs);
export const bucketFor = (runs: number): Bucket => runs <= 5 ? '0-5' : runs <= 10 ? '6-10' : '11+';

/** Only accept contiguous seq. Replays and duplicate delivery cannot inflate a score. */
export function applyBall(state: ScoreState, ball: Ball, match: Pick<Match, 'id' | 'oversPerInnings'>): ScoreState {
  if (ball.seq <= state.seq) return state;
  if (ball.seq !== state.seq + 1) throw new Error('Sequence gap');
  const prev = state.innings[ball.innings] ?? blankInnings(ball.innings);
  const batting = { ...prev.batting };
  const batter = (id: number): Batter => ({ ...(batting[id] ?? { id, runs: 0, balls: 0, fours: 0, sixes: 0, out: false }) });
  const striker = batter(ball.batsmanId);
  striker.runs += ball.runs;
  if (ball.extraType !== 'Wide') striker.balls++;
  if (ball.runs === 4) striker.fours++;
  if (ball.runs === 6) striker.sixes++;
  batting[striker.id] = striker;
  if (ball.wicket) {
    const dismissed = batter(ball.dismissedPlayerId ?? ball.batsmanId);
    dismissed.out = true; dismissed.dismissal = ball.wicketType ?? 'Out'; batting[dismissed.id] = dismissed;
  }
  const bowler = { ...(prev.bowling[ball.bowlerId] ?? { id: ball.bowlerId, legal: 0, runs: 0, wickets: 0 }) };
  bowler.legal += Number(ball.isLegalDelivery);
  bowler.runs += ball.runs + (ball.isLegalDelivery ? 0 : ball.extras);
  if (ball.wicket && ['Bowled','Caught','Lbw','Stumped','HitWicket'].includes(ball.wicketType ?? '')) bowler.wickets++;
  const inn: Innings = {
    ...prev, runs: prev.runs + ball.runs + ball.extras, wickets: prev.wickets + Number(ball.wicket),
    legal: prev.legal + Number(ball.isLegalDelivery), extras: prev.extras + ball.extras,
    batting, bowling: { ...prev.bowling, [bowler.id]: bowler },
    currentOver: [...(prev.currentOver[0]?.over === ball.over ? prev.currentOver : []), ball]
  };
  const innings = { ...state.innings, [ball.innings]: inn };
  const target = ball.innings % 2 === 0 && innings[ball.innings - 1] ? innings[ball.innings - 1].runs + 1 : undefined;
  const ended = inn.wickets >= 10 || inn.legal >= match.oversPerInnings * 6 || (target !== undefined && inn.runs >= target);
  const completed = ended && ball.innings % 2 === 0 && match.id !== 'demo';
  const current = ended && !completed ? ball.innings + 1 : ball.innings;
  if (current !== ball.innings) innings[current] = blankInnings(current);
  // Retain the current pair plus previous innings during a rollover.
  for (const k of Object.keys(innings)) if (+k < current - 2) delete innings[+k];
  return { seq: ball.seq, current, innings, completed, recent: [ball, ...state.recent].slice(0, 120) };
}

/** Next over not yet started, including early rollover; the server remains the arbiter. */
export function nextPrediction(state: ScoreState, limit: number, demo: boolean): { innings: number; over: number } | null {
  if (state.completed) return null;
  const inn = state.innings[state.current] ?? blankInnings(state.current);
  let over = (inn.currentOver.at(-1)?.over ?? 0) + 1;
  // A current over with wides at ball 1 has already started, too.
  if (over <= limit) return { innings: state.current, over };
  if (demo || state.current % 2 === 1) return { innings: state.current + 1, over: 1 };
  return null;
}

// Seed from the server's atomic snapshot. Never replay deliveries at or below lastSeq into these totals.
export function scoreFromSnapshot(snapshot: Snapshot): ScoreState {
  const innings: Record<number, Innings> = {};
  for (const i of snapshot.scoreboard.innings) {
    innings[i.inningsNumber] = {
      number:i.inningsNumber, runs:i.runs, wickets:i.wickets, legal:i.legalBalls,
      extras:i.extras.total, currentOver:i.currentOver,
      batting:Object.fromEntries(i.batting.map(b=>[b.playerId,{id:b.playerId,runs:b.runs,balls:b.balls,fours:b.fours,sixes:b.sixes,out:b.isOut,dismissal:b.dismissal??undefined}])),
      bowling:Object.fromEntries(i.bowling.map(b=>{const [over,ball]=b.overs.split('.').map(Number);return [b.playerId,{id:b.playerId,legal:over*6+(ball||0),runs:b.runs,wickets:b.wickets}];}))
    };
  }
  return {seq:snapshot.lastSeq,current:snapshot.scoreboard.match.currentInnings,innings,completed:snapshot.scoreboard.match.status==='Completed',recent:[]};
}
