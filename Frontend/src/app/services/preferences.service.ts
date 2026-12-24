import { Injectable,signal } from '@angular/core';
type InstallEvent=Event & {prompt:()=>Promise<void>;userChoice:Promise<{outcome:string}>};
@Injectable({providedIn:'root'})
export class PreferencesService{
  theme=signal<'light'|'dark'>('light');
  canInstall=signal(false);
  private installEvent?:InstallEvent;
  constructor(){
    try{this.theme.set(localStorage.getItem('krikbuzz-theme')==='dark'?'dark':'light');}catch{}
    this.apply();
    window.addEventListener('beforeinstallprompt',e=>{e.preventDefault();this.installEvent=e as InstallEvent;this.canInstall.set(true);});
    window.addEventListener('appinstalled',()=>{this.installEvent=undefined;this.canInstall.set(false);});
  }
  toggle(){this.theme.update(v=>v==='light'?'dark':'light');this.apply();}
  private apply(){document.documentElement.dataset['theme']=this.theme();try{localStorage.setItem('krikbuzz-theme',this.theme());}catch{}}
  async install(){if(!this.installEvent)return;const ev=this.installEvent;this.installEvent=undefined;this.canInstall.set(false);await ev.prompt();await ev.userChoice;}
}
