// Local production-build preview: static SPA + HTTP/WebSocket proxy. Not an internet-facing server.
import http from 'node:http';
import https from 'node:https';
import path from 'node:path';
import { readFile,stat } from 'node:fs/promises';
const root=path.resolve('dist/krikbuzz-live/browser');
const target=new URL(process.env.BACKEND_URL||'http://localhost:5080');
const transport=target.protocol==='https:'?https:http;
const port=Number(process.env.PORT||4200);
const isProxy=p=>/^\/(?:api(?:\/|$)|hubs(?:\/|$)|ws(?:\/|$)|\.well-known\/)/.test(p);
const proxyOptions=req=>({hostname:target.hostname,port:target.port||undefined,method:req.method,path:req.url,headers:{...req.headers,host:target.host}});
const mime={'.html':'text/html; charset=utf-8','.js':'text/javascript; charset=utf-8','.css':'text/css; charset=utf-8','.json':'application/json','.webmanifest':'application/manifest+json','.png':'image/png','.ico':'image/x-icon'};
const server=http.createServer(async(req,res)=>{
  try{
    const pathname=new URL(req.url,'http://localhost').pathname;
    if(isProxy(pathname)){const upstream=transport.request(proxyOptions(req),response=>{res.writeHead(response.statusCode,response.headers);response.pipe(res);});upstream.on('error',()=>{if(!res.headersSent)res.writeHead(502,{'Content-Type':'application/json'});res.end(JSON.stringify({detail:'Backend unreachable'}));});req.pipe(upstream);return;}
    let file=path.resolve(root,'.'+decodeURIComponent(pathname));
    if(file!==root&&!file.startsWith(root+path.sep)){res.writeHead(403);res.end();return;}
    try{if(!(await stat(file)).isFile())throw Error();}catch{if(path.extname(pathname)){res.writeHead(404);res.end();return;}file=path.join(root,'index.html');}
    const data=await readFile(file);res.writeHead(200,{'Content-Type':mime[path.extname(file)]||'application/octet-stream','Cache-Control':file.endsWith('sw.js')||file.endsWith('index.html')?'no-cache':'public, max-age=3600'});res.end(data);
  }catch{res.writeHead(500);res.end('Preview failed. Run npm run build first.');}
});
server.on('upgrade',(req,socket,head)=>{
  if(!isProxy(new URL(req.url,'http://localhost').pathname)){socket.destroy();return;}
  const upstream=transport.request(proxyOptions(req));
  upstream.on('upgrade',(res,remote,remoteHead)=>{
    socket.write('HTTP/1.1 '+res.statusCode+' '+res.statusMessage+'\r\n'+Object.entries(res.headers).map(([k,v])=>k+': '+v).join('\r\n')+'\r\n\r\n');
    if(head.length)remote.write(head);if(remoteHead.length)socket.write(remoteHead);
    socket.pipe(remote);remote.pipe(socket);socket.on('error',()=>remote.destroy());remote.on('error',()=>socket.destroy());
  });
  upstream.on('response',res=>{socket.write('HTTP/1.1 '+res.statusCode+' '+res.statusMessage+'\r\nConnection: close\r\n\r\n');socket.end();res.resume();});
  upstream.on('error',()=>socket.destroy());upstream.end();
});
server.listen(port,'localhost',()=>console.log('Krikbuzz production preview http://localhost:'+port+' -> '+target.origin));
