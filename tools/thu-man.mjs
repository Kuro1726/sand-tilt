// Bots play Docs/man-choi.html's rules to measure difficulty:  node tools/thu-man.mjs Docs/man-choi.html 12 4   (4 = level: 0 none, 1 wall, 2 ice, 3 lock, 4 all)
import fs from 'fs';
const src=fs.readFileSync(process.argv[2],'utf8');const code=src.includes('<script id="rules">')?src.split('<script id="rules">')[1].split('</script>')[0]:src;
const R=new Function(code+';return RULES')();let seedR=1;const rnd=()=>{seedR=(Math.imul(seedR,1103515245)+12345)>>>0;return (seedR>>>8)/16777216};
const dist=(a,b)=>Math.abs(a.col-b.col)+Math.abs(a.row-b.row);
const bots={random:s=>{const c=s.choices();return c[rnd()*c.length|0]},
 casual:s=>{const f=s.floor(),c=s.choices(),g=c.filter(b=>f[b.k]>3);return g.length?g[rnd()*g.length|0]:s.used()<4?c[rnd()*c.length|0]:null},
 careful:s=>{const f=s.floor(),c=s.choices();if(!c.length)return null;const on=k=>s.slots.filter(b=>b&&b.k===k).length;
  const g=c.filter(b=>f[b.k]>3&&on(b.k)<2&&s.used()<4).sort((a,b)=>f[b.k]-f[a.k]);if(g.length)return g[0];
  if(s.used()>=5||s.slots.some(b=>b&&f[b.k]))return null;
  const hid=s.cols.flat().filter(b=>f[b.k]>0),d=b=>Math.min(99,...hid.map(h=>dist(h,b)));return c.sort((a,b)=>d(a)-d(b))[0]}};
const run=(lv,bot,gap)=>{const s=R.create(lv);let next=30,maxU=0,n5=0;while(s.state==='play'&&s.tick<60*400){if(s.tick>=next){const c=bots[bot](s);if(c)s.tap(c);next=s.tick+gap*(.6+rnd()*.8)}s.step();s.events.length=0;const u=s.used();maxU=Math.max(maxU,u);if(u===5)n5++}return{win:s.state==='win',t:s.tick/60,maxU,n5:n5/60,left:s.left}};
const med=a=>a.sort((x,y)=>x-y)[a.length>>1];
if(process.argv[3]==="scan"){const t0=Date.now();for(const seed of process.argv[5].split(",").map(Number)){if(Date.now()-t0>50000)break;const lv={seed,jitter:+process.argv[4]},p=(b,n)=>{const r=Array.from({length:n},()=>run(lv,b,42)),w=r.filter(x=>x.win);return w.length+"/"+n+" "+med(r.map(x=>x.t)).toFixed(0)+"s full "+med(r.map(x=>x.n5)).toFixed(0)};console.log(process.argv[4],seed,"| rnd",p("random",5),"| cas",p("casual",7),"| care",p("careful",5))}}
else{const n=+process.argv[3]||20;for(const b in bots){const r=Array.from({length:n},()=>run(R.LEVELS[+process.argv[4]||0],b,45));console.log(b,'win',r.filter(x=>x.win).length+'/'+n,'win time',med(r.filter(x=>x.win).map(x=>x.t))?.toFixed(0),'lose time',med(r.filter(x=>!x.win).map(x=>x.t))?.toFixed(0),'sec at 5/5',med(r.map(x=>x.n5)).toFixed(1),'unfinished',r.filter(x=>!x.win&&x.t>=399).length)}
const s=R.create(R.LEVELS[+process.argv[4]||0]);console.log('buckets',s.total,s.cols.map(c=>c.map(b=>'?typr'.replace('typr','tyrp')[b.k]+b.cap).join(' ')))}
