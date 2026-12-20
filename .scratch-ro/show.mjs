import fs from 'fs'; import path from 'path';
const stem = process.argv[2]; const root = path.resolve('..','content','dino',stem);
const pieces = JSON.parse(fs.readFileSync(path.join(root,'translations','pieces.json'),'utf8'));
pieces.forEach((p,i)=>console.log(`${i+1}|${p}`));
