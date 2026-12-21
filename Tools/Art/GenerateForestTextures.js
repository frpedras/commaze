// Generate seamless color/height maps for the Forest level.
// Run from the project root with: node Tools/Art/GenerateForestTextures.js
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const size = 512;
const folder = path.join('Assets', 'Materials', 'Forest');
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
writeMap('MossyFieldstone',(u,v,x,y)=>{
  const warp=fbm(u,v,71), grain=hash(x,y,17);
  const px=(u+(warp-.5)*.045)*7, py=(v+(fbm(u,v,83)-.5)*.045)*8;
  const ix=Math.floor(px), iy=Math.floor(py);
  let first=1e9, second=1e9, id=0;
  for(let dy=-2;dy<=2;dy++) for(let dx=-2;dx<=2;dx++) {
    const a=ix+dx,b=iy+dy, hx=mod(a,7),hy=mod(b,8);
    const sx=a+.17+.66*hash(hx,hy,31), sy=b+.17+.66*hash(hx,hy,53);
    const d=(px-sx)**2+(py-sy)**2;
    if(d<first){second=first;first=d;id=hash(hx,hy,101);} else if(d<second)second=d;
  }
  const edge=smooth(.018,.19,Math.sqrt(second)-Math.sqrt(first));
  const detail=fbm(u,v,131), moss=smooth(.49,.65,fbm(u,v,211)+(1-edge)*.05);
  let stone=color([.25,.28,.24],[.48,.46,.36],clamp(id*.5+detail*.5));
  stone=color([.13,.16,.12],stone,edge);
  const green=color([.19,.28,.10],[.40,.48,.19],detail*.8+grain*.2);
  let rgb=color(stone,green,moss*.87);
  rgb=rgb.map(c=>c*(.90+grain*.18));
  return [...rgb,clamp(.17+edge*.50+detail*.19+moss*.10+grain*.035)];
});
writeMap('ForestLitter',(u,v,x,y)=>{
  const n=fbm(u,v,301), grain=hash(x,y,521);
  let rgb=color([.13,.16,.07],[.34,.36,.15],n);
  rgb=color(rgb,[.30,.40,.12],smooth(.48,.69,fbm(u,v,333))*.65);
  let h=.24+n*.25+grain*.06;
  const cells=19, px=u*cells,py=v*cells,ix=Math.floor(px),iy=Math.floor(py);
  for(let dy=-1;dy<=1;dy++) for(let dx=-1;dx<=1;dx++) {
    const a=ix+dx,b=iy+dy,hx=mod(a,cells),hy=mod(b,cells);
    if(hash(hx,hy,401)<.23)continue;
    const lx=px-a-.12-.76*hash(hx,hy,403), ly=py-b-.12-.76*hash(hx,hy,405);
    const angle=hash(hx,hy,407)*Math.PI*2, cs=Math.cos(angle),sn=Math.sin(angle);
    const along=lx*cs+ly*sn, across=-lx*sn+ly*cs;
    const length=.32+hash(hx,hy,409)*.26, width=length*.38;
    const shape=1-(along/length)**2-Math.abs(across/width);
    if(shape<=0)continue;
    const tone=hash(hx,hy,413);
    let leaf=color([.28,.24,.075],[.58,.44,.17],tone);
    if(tone>.67)leaf=color([.24,.32,.08],[.43,.48,.14],tone);
    const vein=1-smooth(.015,.048,Math.abs(across));
    leaf=leaf.map(c=>c*(.85+.14*grain+vein*.22));
    rgb=color(rgb,leaf,smooth(0,.15,shape)); h+=smooth(0,.2,shape)*.19;
  }
  return [...rgb.map(c=>c*(.93+grain*.13)),clamp(h)];
});
writeMap('OldOak',(u,v,x,y)=>{
  const n=fbm(u,v,601), grain=hash(x,y,611);
  const bend=noise(u,v,5,621)*.9+noise(u,v,13,623)*.18;
  const line=Math.abs(Math.sin((u*34+bend)*Math.PI*2));
  const groove=1-smooth(.07,.38,line);
  const rgb=color([.19,.12,.065],[.47,.31,.16],n*.8+grain*.2);
  const moss=smooth(.60,.78,fbm(u,v,641))*.35;
  const out=color(rgb.map(c=>c*(1-groove*.29)),[.24,.32,.10],moss);
  return [...out,clamp(.36+n*.25-groove*.17+grain*.04)];
});
