// Draws every menu picture into unity/Assets/_Project/Art/UI: node tools/ve-giao-dien/ve.mjs
import http from 'http';import fs from 'fs';import {spawn} from 'child_process';import os from 'os';import path from 'path';import {fileURLToPath} from 'url';
const root=fileURLToPath(new URL('../../unity/Assets/_Project/',import.meta.url)),dir=path.join(root,'Art/UI/');
const prof=fs.mkdtempSync(path.join(os.tmpdir(),'sand-art-'));let ch;
const end=async()=>{ch.kill();srv.close();for(let i=0;i<20;i++){try{fs.rmSync(prof,{recursive:true,force:true});if(!fs.existsSync(prof))break}catch{}await new Promise(r=>setTimeout(r,300))}process.exit()};
const srv=http.createServer((q,r)=>{const u=new URL(q.url,'http://x');
 if(u.pathname==='/save'){const b=[];q.on('data',d=>b.push(d));q.on('end',()=>{const o=u.searchParams.get('o');fs.writeFileSync(o||path.join(dir,u.searchParams.get('n')+'.png'),Buffer.concat(b));r.end()});return}
 if(u.pathname==='/done'){r.end();console.log(u.search?decodeURIComponent(u.search):'drawn');end();return}
 const f=u.pathname==='/'?fileURLToPath(new URL('index.html',import.meta.url)):u.pathname.startsWith('/goc/')?fileURLToPath(new URL('.'+path.posix.normalize(u.pathname),import.meta.url)):path.join(root,path.normalize(u.pathname));fs.readFile(f,(e,d)=>{r.writeHead(e?404:200,{'Content-Type':f.endsWith('.html')?'text/html; charset=utf-8':f.endsWith('.png')?'image/png':'application/octet-stream'});r.end(d||'')});
}).listen(5198,'127.0.0.1',()=>{ch=spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--user-data-dir='+prof,'--no-first-run','http://127.0.0.1:5198/'+(process.argv[2]?'?sheet='+encodeURIComponent(process.argv[2]):'')],{stdio:'ignore'})});setTimeout(()=>{console.log('timeout');end()},50000);
