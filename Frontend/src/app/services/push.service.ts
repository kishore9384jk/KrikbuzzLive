import { Injectable,inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type {PushSubscriptionDto} from '../models/api.models';
@Injectable({providedIn:'root'})
export class PushService {
  private http=inject(HttpClient);
  supported(){return window.isSecureContext&&'serviceWorker' in navigator&&'PushManager' in window&&'Notification' in window;}
  list(){return firstValueFrom(this.http.get<PushSubscriptionDto[]>('/api/push/subscriptions'));}
  async subscribe(matchId:string){
    if(!this.supported())throw Error('Wicket notifications require a supported browser and HTTPS or localhost.');
    const registration=await navigator.serviceWorker.getRegistration();
    if(!registration?.active)throw Error('Install or reload the production app to activate its service worker.');
    const config=await firstValueFrom(this.http.get<{enabled:boolean;publicKey:string|null}>('/api/push/config'));
    if(!config.enabled||!config.publicKey)throw Error('Wicket notifications are not enabled on the match server.');
    const permission=await Notification.requestPermission();
    if(permission!=='granted')throw Error('Notification permission was not granted.');
    const bytes=Uint8Array.from(atob(config.publicKey.replace(/-/g,'+').replace(/_/g,'/').padEnd(Math.ceil(config.publicKey.length/4)*4,'=')),c=>c.charCodeAt(0));
    let sub=await registration.pushManager.getSubscription();
    if(!sub)sub=await registration.pushManager.subscribe({userVisibleOnly:true,applicationServerKey:bytes});
    const data=sub.toJSON();
    if(!data.endpoint||!data.keys?.['p256dh']||!data.keys?.['auth'])throw Error('Browser subscription is incomplete.');
    return firstValueFrom(this.http.post<PushSubscriptionDto>('/api/push/matches/'+encodeURIComponent(matchId),{endpoint:data.endpoint,keys:{p256dh:data.keys['p256dh'],auth:data.keys['auth']}}));
  }
  async unsubscribe(id:string){await firstValueFrom(this.http.delete('/api/push/subscriptions/'+encodeURIComponent(id)));}
}
