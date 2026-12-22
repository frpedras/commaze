// Generate seamless color/height maps for the Retro level.
// Run from the project root with: node Tools/Art/GenerateRetroTextures.js
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const size = 512;
const folder = path.join('Assets', 'Materials', 'Retro');
fs.mkdirSync(folder, { recursive: true });
const clamp = x => Math.max(0, Math.min(1, x));
const smooth = (a, b, x) => { const t = clamp((x-a)/(b-a)); return t*t*(3-2*t); };
const mix = (a,b,t) => a+(b-a)*t;
const mod = (x,n) => ((x%n)+n)%n;
function hash(x,y,seed) {
  let h = Math.imul(x ^ seed, 374761393) + Math.imul(y, 668265263);
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}
function noise(u,v,n,seed) {
  let x=u*n, y=v*n, ix=Math.floor(x), iy=Math.floor(y);
  let fx=x-ix, fy=y-iy; fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy);
  const h=(a,b)=>hash(mod(a,n),mod(b,n),seed);
  return mix(mix(h(ix,iy),h(ix+1,iy),fx),mix(h(ix,iy+1),h(ix+1,iy+1),fx),fy);
}
function fbm(u,v,s) {
  return noise(u,v,4,s)*.43+noise(u,v,9,s+1)*.27+noise(u,v,21,s+2)*.17+
    noise(u,v,48,s+3)*.09+noise(u,v,113,s+4)*.04;
}
const color = (a,b,t) => a.map((v,i)=>mix(v,b[i],t));
function crc32(buf) {
  let c=0xffffffff;
  for (const b of buf) { c ^= b; for(let j=0;j<8;j++) c=(c>>>1)^((c&1)?0xedb88320:0); }
  return (c^0xffffffff)>>>0;
}
function chunk(type,data) {
  const tag=Buffer.from(type), out=Buffer.alloc(data.length+12);
  out.writeUInt32BE(data.length); tag.copy(out,4); data.copy(out,8);
  out.writeUInt32BE(crc32(Buffer.concat([tag,data])),8+data.length); return out;
}
function writeMap(name, sample) {
  if(process.argv.includes('--sand-only') && name!=='RetroSand') return;
  if(process.argv.includes('--ceiling-only') && name!=='RetroCeiling') return;
  const raw=Buffer.alloc((size*4+1)*size);
  for(let y=0;y<size;y++) for(let x=0;x<size;x++) {
    const p=sample(x/size,y/size,x,y), o=y*(size*4+1)+1+x*4;
    for(let i=0;i<4;i++) raw[o+i]=Math.round(clamp(p[i])*255);
  }
  const hdr=Buffer.alloc(13); hdr.writeUInt32BE(size,0); hdr.writeUInt32BE(size,4); hdr[8]=8; hdr[9]=6;
  fs.writeFileSync(path.join(folder,name+'.png'),Buffer.concat([
    Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',hdr),
    chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))
  ]));
}

// Red brick with staggered mortar courses.
writeMap('RetroBrick',(u,v,x,y)=>{
  const yy=v*8, row=Math.floor(yy), fy=yy-row;
  const xx=u*4+((row&1)? .5:0), col=Math.floor(xx), fx=xx-col;
  const edge=smooth(.018,.075,Math.min(fx,1-fx,fy*.7,(1-fy)*.7));
  const n=fbm(u,v,401), grain=hash(x,y,409), brick=hash(mod(col,4),row,419);
  let rgb=color([.40,.12,.065],[.76,.31,.16],brick*.53+n*.47);
  rgb=rgb.map(c=>c*(.92+grain*.16));
  rgb=color([.25,.19,.15],rgb,edge);
  return [...rgb,.23+edge*.43+n*.08+grain*.03];
});
// Narrow varnished wood planks.
writeMap('RetroWood',(u,v,x,y)=>{
  const xx=u*12, col=Math.floor(xx), fx=xx-col;
  const yy=v*3+hash(col,0,421), row=Math.floor(yy), fy=yy-row;
  const edge=smooth(.01,.055,Math.min(fx,1-fx,fy*.7,(1-fy)*.7));
  const n=fbm(u,v,431), grain=.5+.5*Math.sin(2*Math.PI*(u*87+noise(u,v,9,433)*1.3));
  let rgb=color([.36,.19,.075],[.66,.40,.17],hash(col,mod(row,3),439)*.38+n*.42+grain*.2);
  rgb=color([.19,.10,.045],rgb,edge);
  return [...rgb,.25+edge*.37+grain*.03];
});
// Wind-shaped sand, with soft ripples and fine mineral grains.
writeMap('RetroSand',(u,v,x,y)=>{
  const n=fbm(u,v,457), grain=hash(x,y,461);
  const phase=2*Math.PI*(v*8+u*2+noise(u,v,4,463)*.65+noise(u,v,9,467)*.12);
  const ripple=Math.pow(.5+.5*Math.sin(phase),2);
  const fine=noise(u,v,113,479);
  let rgb=color([.64,.43,.22],[.88,.70,.41],n*.65+ripple*.22+fine*.13);
  rgb=rgb.map(c=>c*(.94+.12*grain));
  return [...rgb,.35+ripple*.23+n*.10+grain*.035];
});
// Light grey acoustic ceiling tiles.
writeMap('RetroCeiling',(u,v,x,y)=>{
  const fx=(u*4)%1, fy=(v*4)%1;
  const edge=smooth(.008,.045,Math.min(fx,1-fx,fy,1-fy));
  const grain=hash(x,y,443), n=fbm(u,v,449);
  let rgb=color([.72,.72,.72],[.87,.87,.87],n*.7+grain*.3);
  rgb=color([.49,.49,.49],rgb,edge);
  return [...rgb,.22+edge*.4+grain*.05];
});
