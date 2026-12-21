// Generate seamless color/height maps for the Cafe level.
// Run from the project root with: node Tools/Art/GenerateCafeTextures.js
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const size = 512;
const folder = path.join('Assets', 'Materials', 'Cafe');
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

// Soft lime plaster with fine mineral flecks.
writeMap('CafePlaster',(u,v,x,y)=>{
  const n=fbm(u,v,231), grain=hash(x,y,233);
  const rgb=color([.51,.27,.16],[.73,.46,.29],n*.88+grain*.12);
  return [...rgb,.42+n*.14+grain*.025];
});
// Warm oak trim.
writeMap('CafeOak',(u,v,x,y)=>{
  const n=fbm(u,v,241), grain=hash(x,y,251);
  const line=Math.abs(Math.sin(2*Math.PI*(u*27+noise(u,v,5,257)*.9+noise(u,v,13,263)*.15)));
  const groove=1-smooth(.06,.35,line);
  const rgb=color([.19,.08,.04],[.45,.24,.12],n*.8+grain*.2).map(c=>c*(1-groove*.22));
  return [...rgb,.46+n*.16-groove*.12];
});
// Alternating glazed cream and muted teal tiles.
writeMap('CafeTiles',(u,v,x,y)=>{
  const xx=u*8, yy=v*8, ix=Math.floor(xx), iy=Math.floor(yy);
  const fx=xx-ix, fy=yy-iy, edge=smooth(.008,.045,Math.min(fx,1-fx,fy,1-fy));
  const n=fbm(u,v,271), speck=hash(x,y,277), tone=hash(ix,iy,281);
  let rgb=((ix+iy)&1)?color([.16,.29,.28],[.28,.43,.39],n*.7+tone*.3)
    :color([.65,.53,.36],[.83,.72,.52],n*.7+tone*.3);
  rgb=rgb.map(c=>c*(.96+speck*.08));
  rgb=color([.22,.19,.15],rgb,edge);
  return [...rgb,.26+edge*.35+n*.06+speck*.02];
});
