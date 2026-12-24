import { Injectable, OnDestroy, signal, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HttpTransportType, LogLevel } from '@microsoft/signalr';
import { MatchesService } from './matches.service';
import { AuthService } from './auth.service';
import type { ChatMessage } from '../models/api.models';

@Injectable()
export class ChatService implements OnDestroy {
  private auth = inject(AuthService);
  private api = inject(MatchesService);
  readonly historyError = signal('');
  readonly messages = signal<ChatMessage[]>([]);
  readonly status = signal<'signed-out'|'connecting'|'connected'|'reconnecting'|'disconnected'>('signed-out');
  private hub?: HubConnection;
  private generation = 0;
  private retry?: ReturnType<typeof setTimeout>;
  private matchId = '';
  add(message: ChatMessage) {
    if (message.matchId !== this.matchId) return;
    this.messages.update(ms => ms.some(m => m.id === message.id) ? ms : [...ms, message].sort((a,b)=>a.id-b.id).slice(-150));
  }
  async connect(matchId: string) {
    const generation = ++this.generation;
    clearTimeout(this.retry);
    const old = this.hub; this.hub = undefined;
    if (old) await old.stop().catch(() => undefined);
    if (generation !== this.generation) return;
    this.messages.set([]); this.historyError.set('');
    this.matchId = matchId;
    if (!this.auth.user()) { this.status.set('signed-out'); return; }
    this.status.set('connecting');
    const hub = new HubConnectionBuilder()
      .withUrl('/hubs/chat', {
        accessTokenFactory: () => this.auth.token(),
        transport: HttpTransportType.WebSockets, skipNegotiation: true,
        withCredentials: false
      })
      .withAutomaticReconnect([0, 1000, 3000, 6000, 12000])
      .configureLogging(LogLevel.Warning).build();
    this.hub = hub;
    hub.on('chat', (message: ChatMessage) => { if (this.hub === hub) this.add(message); });
    hub.onreconnecting(() => { if (this.hub === hub) this.status.set('reconnecting'); });
    hub.onreconnected(async () => {
      if (this.hub !== hub) return;
      try { await hub.invoke('JoinMatch', matchId); if (this.hub === hub) {this.status.set('connected');void this.history(hub,matchId);} }
      catch { await hub.stop(); }
    });
    hub.onclose(() => {
      if (this.hub !== hub) return;
      this.status.set('disconnected');
      this.retry = setTimeout(() => { if (this.hub === hub) void this.connect(matchId); }, 4000);
    });
    try {
      await hub.start();
      if (this.hub !== hub) return;
      await hub.invoke('JoinMatch', matchId);
      if (this.hub === hub) {this.status.set('connected');void this.history(hub,matchId);}
    } catch {
      if (this.hub !== hub) return;
      this.status.set('disconnected');
      await hub.stop().catch(() => undefined);
      this.retry = setTimeout(() => { if (this.hub === hub) void this.connect(matchId); }, 4000);
    }
  }
  private async history(hub:HubConnection,id:string){
    try{const rows=await this.api.chatHistory(id);if(this.hub===hub){rows.forEach(m=>this.add(m));this.historyError.set('');}}
    catch{if(this.hub===hub)this.historyError.set('Could not load previous chat messages.');}
  }
  stop() {
    this.generation++; clearTimeout(this.retry);
    const hub = this.hub; this.hub = undefined; void hub?.stop();
    this.status.set('signed-out');this.messages.set([]);this.historyError.set('');
  }
  ngOnDestroy() { this.stop(); }
}
