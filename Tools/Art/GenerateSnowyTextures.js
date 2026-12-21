// Generate seamless color/height maps for the Snowy level.
// Run from the project root with: node Tools/Art/GenerateSnowyTextures.js
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const size = 512;
const folder = path.join('Assets', 'Materials', 'Snowy');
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

// Frosted limestone blocks, with staggered courses and softened mortar.
writeMap('VillageStone',(u,v,x,y)=>{
  const grain=hash(x,y,49), detail=fbm(u,v,53);
  const vv=v*8+(noise(u,v,21,61)-.5)*.11;
  const row=Math.floor(vv), fy=vv-row;
  const uu=u*5+(row%2===0 ? 0 : .5)+(noise(u,v,21,67)-.5)*.09;
  const col=Math.floor(uu), fx=uu-col;
  const edge=smooth(.012,.085,Math.min(fx,1-fx,fy*.75,(1-fy)*.75));
  const block=hash(mod(col,5),mod(row,8),71);
  const fleck=noise(u,v,113,73);
  let rgb=color([.29,.34,.38],[.56,.56,.52],block*.55+detail*.45);
  const bevel=(1-smooth(.025,.16,1-fy))*.12-(1-smooth(.025,.14,fy))*.10;
  rgb=rgb.map(c=>c*(.93+fleck*.12+bevel));
  rgb=color([.19,.23,.26],rgb,edge);
  const frost=smooth(.54,.70,fbm(u,v,79))*.32;
  rgb=color(rgb,[.77,.83,.85],frost).map(c=>c*(.94+.10*grain));
  return [...rgb,clamp(.19+edge*.46+detail*.17+grain*.035)];
});

writeMap('SnowDrifts',(u,v,x,y)=>{
  const grain=hash(x,y,89), n=fbm(u,v,97);
  const ripple=Math.sin(2*Math.PI*(u*11+noise(u,v,5,103)*1.8))*.5+.5;
  const h=clamp(.28+n*.27+ripple*.06+grain*.025);
  const rgb=color([.65,.75,.81],[.91,.94,.94],n*.74+ripple*.16+grain*.10);
  return [...rgb,h];
});

writeMap('WarmTimber',(u,v,x,y)=>{
  const n=fbm(u,v,113), grain=hash(x,y,127);
  const line=Math.abs(Math.sin(2*Math.PI*(u*29+noise(u,v,5,131)*.7+noise(u,v,13,137)*.15)));
  const groove=1-smooth(.06,.35,line);
  const rgb=color([.20,.10,.045],[.49,.27,.11],n*.8+grain*.2).map(c=>c*(1-groove*.36));
  return [...rgb,clamp(.46+n*.20-groove*.19)];
});
