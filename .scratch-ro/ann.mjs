import fs from 'fs'; import path from 'path';
const stem = process.argv[2]; const root = path.resolve('..','content','dino',stem);
const pieces = JSON.parse(fs.readFileSync(path.join(root,'translations','pieces.json'),'utf8'));
let story = fs.readFileSync(path.join(root,'story.md'),'utf8').replace(/\r/g,'');
const marks=[]; const taken=new Uint8Array(story.length);
// longest pieces first to avoid substrings
const order = pieces.map((p,i)=>[p,i]).sort((a,b)=>b[0].length-a[0].length);
const missing=[];
for (const [p,i] of order) { let from=0, found=false; for(;;){ const k=story.indexOf(p,from); if(k<0)break; from=k+1; if(taken[k])continue; let ok=true; for(let j=k;j<k+p.length;j++) if(taken[j]){ok=false;break;} if(!ok)continue; for(let j=k;j<k+p.length;j++) taken[j]=1; marks.push([k,i+1]); found=true; } if(!found) missing.push(i+1); }
marks.sort((a,b)=>b[0]-a[0]);
for (const [k,n] of marks) story = story.slice(0,k)+`⟦${n}⟧`+story.slice(k);
console.log(story.replace(/\n{2,}/g,'\n'));
if (missing.length) console.log('UNPLACED', missing.map(n=>n+'|'+pieces[n-1]).join('\n'));
