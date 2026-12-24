import { readdir,readFile,writeFile } from 'node:fs/promises';
import { createHash } from 'node:crypto';
import path from 'node:path';
const root=path.resolve('dist/krikbuzz-live/browser');
const assets=(await readdir(root,{recursive:true,withFileTypes:true})).filter(i=>i.isFile()).map(i=>path.relative(root,path.join(i.parentPath,i.name)).replaceAll('\\','/')).filter(n=>/\.(?:html|js|css|png|webmanifest|ico|woff2)$/.test(n)&&n!=='sw.js').sort();
const hash=createHash('sha256');for(const file of assets)hash.update(await readFile(path.join(root,file)));
const content=await readFile('tools/sw.template.js','utf8');
await writeFile(path.join(root,'sw.js'),content.replace('__CACHE_NAME__','krikbuzz-shell-'+hash.digest('hex').slice(0,16)).replace('__ASSETS__',JSON.stringify(assets.map(f=>'/'+f))));
console.log('PWA app shell:',assets.length,'assets');
