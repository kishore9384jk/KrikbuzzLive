import { Injectable } from '@angular/core';
import type { Match, Team } from '../models/api.models';
import type { ScoreState } from '../models/score.models';
export interface CachedMatch { match:Match; teams:Team[]; state:ScoreState; savedAt:string }
@Injectable({providedIn:'root'})
export class OfflineService {
  private key(id:string){return 'krikbuzz-v2-score:'+id;}
  read(id:string):CachedMatch|null {
    try {const value=JSON.parse(localStorage.getItem(this.key(id))||'null') as CachedMatch|null;
      return value?.match?.id===id&&Number.isInteger(value.state?.seq)&&Array.isArray(value.teams)&&value.savedAt?value:null;
    }catch{return null;}
  }
  save(value:CachedMatch){
    try{
      // Public match scores only. Bound history and number of saved matches.
      localStorage.setItem(this.key(value.match.id),JSON.stringify({...value,state:{...value.state,recent:value.state.recent.slice(0,60)}}));
      const keys=Object.keys(localStorage).filter(k=>k.startsWith('krikbuzz-v2-score:')).sort((a,b)=>{
        const time=(k:string)=>Date.parse(JSON.parse(localStorage.getItem(k)||'{}').savedAt||'')||0;
        return time(b)-time(a);
      });
      keys.slice(8).forEach(k=>localStorage.removeItem(k));
    }catch{/* Storage may be disabled or full; live connection remains usable. */}
  }
  list():CachedMatch[]{try{return Object.keys(localStorage).filter(k=>k.startsWith('krikbuzz-v2-score:')).map(k=>this.read(k.slice('krikbuzz-v2-score:'.length))).filter((v):v is CachedMatch=>!!v);}catch{return [];}}
}
