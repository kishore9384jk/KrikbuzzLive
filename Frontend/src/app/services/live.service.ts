import { Injectable, signal, inject, OnDestroy } from '@angular/core';
import type { Ball, Commentary, Match, Snapshot } from '../models/api.models';
import { applyBall, emptyScore, scoreFromSnapshot, ScoreState } from '../models/score.models';
import { MatchesService } from './matches.service';
import { socketUrl } from './socket-url';

@Injectable()
export class LiveService implements OnDestroy {
  private api = inject(MatchesService);
  readonly state = signal(emptyScore());
  readonly connection = signal<'loading'|'connecting'|'online'|'reconnecting'|'offline'>('loading');
  readonly notice = signal('');
  private socket?: WebSocket;
  private timer?: ReturnType<typeof setTimeout>;
  private lastActivityTimer?: ReturnType<typeof setInterval>;
  private lastActivity = 0;
  private stopped = true;
  private epoch = 0;
  private attempts = 0;
  private match?: Match;
  private commentary = new Map<number, string>();
  async start(match: Match, seed?:ScoreState, snapshot?:Snapshot) {
    this.stop(); this.stopped = false; const epoch = ++this.epoch; this.match = match;
    this.state.set(seed??(snapshot?scoreFromSnapshot(snapshot):emptyScore())); this.commentary.clear();
    this.connection.set('loading'); this.notice.set('');
    window.addEventListener('online', this.online);
    window.addEventListener('offline', this.offline);
    if (navigator.onLine && !seed && snapshot) {
      try {
        const cursor=snapshot.lastSeq;
        const balls=await this.api.balls(match.id,Math.max(0,cursor-120));
        if(this.stopped||epoch!==this.epoch)return;
        this.state.update(s=>({...s,recent:balls.filter(b=>b.seq<=cursor).reverse().slice(0,120)}));
      }catch{if(this.stopped||epoch!==this.epoch)return;}
    }
    if(this.stopped||epoch!==this.epoch)return;
    this.connect();
  }
  private async refreshCommentary(epoch:number) {
    const id=this.match?.id,cursor=this.state().seq;if(!id||!cursor)return;
    try {
      const balls=await this.api.balls(id,Math.max(0,cursor-120));
      if(this.stopped||epoch!==this.epoch)return;
      const confirmed=new Map(balls.filter(b=>b.seq<=cursor).map(b=>[b.seq,b]));
      this.state.update(s=>({...s,recent:[...new Map([...s.recent.map(b=>[b.seq,b] as const),...confirmed]).values()].sort((a,b)=>b.seq-a.seq).slice(0,120)}));
    }catch{/* Realtime still works even when commentary refresh fails. */}
  }
  private online = () => { if (this.stopped) return; this.disconnectSocket(); this.connect(); };
  private offline = () => { this.disconnectSocket(); this.connection.set('offline'); };
  private connect() {
    if (this.stopped || !this.match) return;
    clearTimeout(this.timer);
    if (!navigator.onLine) { this.connection.set('offline'); return; }
    this.connection.set(this.state().seq ? 'reconnecting' : 'connecting');
    const socket = new WebSocket(socketUrl('/ws', {matchId:this.match.id, since:this.state().seq}));
    this.socket = socket;
    socket.onopen = () => { if (socket !== this.socket) return; this.connection.set('online'); this.notice.set(''); this.attempts = 0; this.lastActivity = Date.now(); void this.refreshCommentary(this.epoch); };
    socket.onmessage = event => {
      if (socket !== this.socket || !this.match) return;
      this.lastActivity = Date.now();
      try {
        const message = JSON.parse(event.data) as Ball | Commentary;
        if (message.matchId !== this.match.id) return;
        if (message.type === 'ball' && Number.isInteger(message.seq)) {
          const update = this.commentary.get(message.seq);
          if (update) message.commentary = update;
          this.commentary.delete(message.seq);
          this.state.update(s => applyBall(s, message, this.match!));
        } else if (message.type === 'commentary') {
          const seq = message.ballSeq;
          if (seq > this.state().seq) {
            this.commentary.set(seq, message.commentary);
            if (this.commentary.size > 300) this.commentary.delete(this.commentary.keys().next().value!);
          } else {
            this.state.update(s => ({...s, recent: s.recent.map(b => b.seq === seq ? {...b,commentary:message.commentary} : b)}));
          }
        }
      } catch {
        this.notice.set('Feed out of sequence. Reconnecting from the last confirmed delivery.');
        socket.close();
      }
    };
    socket.onerror = () => socket.close();
    socket.onclose = () => {
      if (socket !== this.socket || this.stopped) return;
      clearInterval(this.lastActivityTimer);
      this.connection.set(navigator.onLine ? 'reconnecting' : 'offline');
      this.timer = setTimeout(() => this.connect(), Math.min(12000, 600 * 2 ** this.attempts++));
    };
    // An always-live demo should produce balls frequently. A silent TCP failure must not leave a stale live badge.
    this.lastActivityTimer = setInterval(() => {
      if (socket === this.socket && this.match?.id === 'demo' && socket.readyState === WebSocket.OPEN && Date.now() - this.lastActivity > 15000) socket.close();
    }, 5000);
  }
  reconnect() { this.online(); }
  private disconnectSocket() {
    clearTimeout(this.timer); clearInterval(this.lastActivityTimer);
    const socket = this.socket; this.socket = undefined; socket?.close();
  }
  stop() {
    this.stopped = true; this.epoch++; this.disconnectSocket();
    window.removeEventListener('online', this.online); window.removeEventListener('offline', this.offline);
  }
  ngOnDestroy() { this.stop(); }
}
