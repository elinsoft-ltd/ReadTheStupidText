import fs from 'fs'; import path from 'path';
const stem = process.argv[2]; const root = path.resolve('..','content','dino',stem);
const pieces = JSON.parse(fs.readFileSync(path.join(root,'translations','pieces.json'),'utf8'));
const lines = fs.readFileSync(path.resolve(stem+'.txt'),'utf8').split(/\r?\n/).filter(l=>l.trim());
const map = new Map(); let bad=0;
for (const l of lines) { const m = l.match(/^(\d+)\|(.*)$/); if(!m){console.log('BAD LINE',l);bad++;continue;}
  const n=+m[1]; if(map.has(n)){console.log('DUP',n);bad++;} map.set(n,m[2].trim()); }
const out = {};
pieces.forEach((p,i)=>{ const t=map.get(i+1); if(!t){console.log('MISSING',i+1,p);bad++;return;} out[p]=t; });
if (map.size!==pieces.length) console.log('COUNT',map.size,'vs',pieces.length);
const txt = JSON.stringify(out,null,2);
if (/[\u015E\u015F\u0162\u0163]/.test(txt)) { console.log('CEDILLA FOUND'); bad++; }
if (/\b[A-ZĂÂÎȘȚ]{4,}\b/u.test(Object.values(out).join(' '))) console.log('CAPS?', Object.values(out).join(' ').match(/\b[A-ZĂÂÎȘȚ]{4,}\b/gu));
// punctuation end check
pieces.forEach((p,i)=>{const t=out[p]; if(!t) return; const e=p.slice(-1), f=t.slice(-1); if(/[.!?,:;…]/.test(e) && e!==f && !(e==='.'&&f==='…')) console.log('PUNCT',i+1,JSON.stringify(e),JSON.stringify(f));});
if (bad) { console.log('NOT WRITTEN'); process.exit(1); }
fs.writeFileSync(path.join(root,'translations','ro.json'), txt+'\n');
console.log('wrote', Object.keys(out).length);
