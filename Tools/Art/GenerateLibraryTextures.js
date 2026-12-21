// Generate seamless color/height maps for the Library level.
// Run from the project root with: node Tools/Art/GenerateLibraryTextures.js
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const size = 512;
const folder = path.join('Assets', 'Materials', 'Library');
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

// Warm walnut, with fine flowing grain.
writeMap('Walnut',(u,v,x,y)=>{
  const n=fbm(u,v,113), grain=hash(x,y,127);
  const line=Math.abs(Math.sin(2*Math.PI*(u*27+noise(u,v,5,131)*.9+noise(u,v,13,137)*.15)));
  const groove=1-smooth(.06,.35,line);
  const rgb=color([.19,.075,.035],[.46,.24,.10],n*.8+grain*.2).map(c=>c*(1-groove*.22));
  return [...rgb,clamp(.46+n*.16-groove*.12)];
});
// Alternating parquet panels with narrow, dark joints and restrained grain.
writeMap('Parquet',(u,v,x,y)=>{
  const px=u*4, py=v*4, ix=Math.floor(px), iy=Math.floor(py);
  const fx=px-ix, fy=py-iy, vertical=((ix+iy)&1)===0;
  const across=vertical?fx:fy, along=vertical?fy:fx;
  const board=Math.floor(across*4), f=across*4-board;
  const edge=smooth(.008,.045,Math.min(f,1-f,along*.7,(1-along)*.7));
  const tone=hash(mod(ix,4)*4+board,mod(iy,4),181);
  const grain=.5+.5*Math.sin(2*Math.PI*(across*65+noise(u,v,17,191)*.8));
  let rgb=color([.30,.135,.055],[.60,.34,.15],tone*.56+grain*.15+fbm(u,v,193)*.29);
  rgb=color([.13,.061,.027],rgb,edge);
  return [...rgb,.25+edge*.38+grain*.035];
});

