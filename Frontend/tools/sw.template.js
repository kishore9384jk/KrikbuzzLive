/* Generated with content-derived cache version. No authenticated/API request is cached. */
const CACHE='__CACHE_NAME__';
const ASSETS=__ASSETS__;
self.addEventListener('install',event=>event.waitUntil(caches.open(CACHE).then(c=>c.addAll(ASSETS)).then(()=>self.skipWaiting())));
self.addEventListener('activate',event=>event.waitUntil(caches.keys().then(keys=>Promise.all(keys.filter(k=>k.startsWith('krikbuzz-shell-')&&k!==CACHE).map(k=>caches.delete(k)))).then(()=>self.clients.claim())));
self.addEventListener('fetch',event=>{
  const url=new URL(event.request.url);
  if(event.request.method!=='GET'||url.origin!==self.location.origin||url.pathname.startsWith('/api/')||url.pathname.startsWith('/hubs/')||url.pathname.startsWith('/ws')||url.pathname.startsWith('/.well-known/'))return;
  if(event.request.mode==='navigate'){
    event.respondWith(caches.open(CACHE).then(c=>c.match('/index.html')).then(res=>res||fetch(event.request)));
  }else if(ASSETS.includes(url.pathname)){
    event.respondWith(caches.open(CACHE).then(c=>c.match(url.pathname)).then(res=>res||fetch(event.request)));
  }
});
self.addEventListener('push',event=>{
  let payload;try{payload=event.data?.json();}catch{return;}
  const n=payload?.notification;if(!n?.title)return;
  event.waitUntil(self.registration.showNotification(n.title,{body:n.body||'',tag:n.tag,icon:'/icons/icon-192.png',data:n.data||{}}));
});
self.addEventListener('notificationclick',event=>{
  event.notification.close();
  const raw=event.notification.data?.url||'/matches/demo';
  let target=new URL('/matches/demo',self.location.origin);
  try{const u=new URL(raw,self.location.origin);if(u.origin===self.location.origin&&u.pathname.startsWith('/matches/'))target=u;}catch{}
  event.waitUntil(self.clients.matchAll({type:'window',includeUncontrolled:true}).then(async clients=>{
    const existing=clients.find(c=>new URL(c.url).origin===self.location.origin);
    if(existing){await existing.navigate(target.href);await existing.focus();}else await self.clients.openWindow(target.href);
  }));
});
